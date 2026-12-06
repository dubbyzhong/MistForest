using System;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Directories.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MistForest.Core.Protocol;
using MistForest.Core.Protocol.Wire.Auth;
using MistForest.Server.Auth;
using MistForest.Server.Auth.Email;
using MistForest.Server.Utils;
using MistForestCore.Utils;
using Serilog;
using Tomlyn;

namespace MistForest.Server
{
    internal static class Program
    {
        internal static readonly JsonSerializerOptions JsonOptions = ConfigureJsonOptions(new());
        private static readonly ProjectDirectories _projectDir = ProjectDirectories.From(
            "com",
            "HitSZ-MistStudio",
            "MistForest"
        );
        internal static ServerConfig ServerConfig = new();

        private static JsonSerializerOptions ConfigureJsonOptions(JsonSerializerOptions options)
        {
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
            return options;
        }

        private static async Task Main(string[] args)
        {
            Directory.CreateDirectory(_projectDir.ConfigDir);
            if (
                TomlSerializer.Deserialize<ServerConfig>(
                    File.ReadAllText(Path.Combine(_projectDir.ConfigDir, "server.toml")),
                    options: new TomlSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                    }
                )
                is ServerConfig config
            )
            {
                ServerConfig = config;
            }
            Directory.CreateDirectory(ServerConfig.Log.Path);
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Is(ServerConfig.Log.Level)
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(ServerConfig.Log.Path, "server-.log"),
                    rollingInterval: ServerConfig.Log.Roll,
                    retainedFileCountLimit: ServerConfig.Log.RetainCount
                )
                .CreateLogger();
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
            string connectionString =
                builder.Configuration.GetConnectionString("AuthDatabase")
                ?? throw new InvalidOperationException(
                    "Missing connection string: ConnectionStrings:AuthDatabase"
                );
            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                ConfigureJsonOptions(options.SerializerOptions);
            });
            if (builder.Environment.IsDevelopment())
            {
                // Unity Build & Run serves the page from a separate, changing local port.
                builder.Services.AddCors(options =>
                    options.AddPolicy("LocalWebGL", policy =>
                        policy
                            .SetIsOriginAllowed(IsLocalWebGLOrigin)
                            .WithMethods("POST")
                            .WithHeaders("Content-Type")
                            .AllowCredentials()
                    )
                );
            }
            builder.Services.AddDbContext<AuthDbContext>(options =>
                options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention()
            );
            builder.Services.AddScoped<IPasswordHasher<AuthAccount>, PasswordHasher<AuthAccount>>();
            builder.Services.AddScoped(services =>
                AuthService.New(
                    services.GetRequiredService<AuthDbContext>(),
                    services.GetRequiredService<IPasswordHasher<AuthAccount>>()
                )
            );
            builder.Services.AddSingleton<GameServer>();
            builder.Services.AddHostedService(service => service.GetRequiredService<GameServer>());
            builder.Services.AddSingleton<AuthClean>();
            builder.Services.AddHostedService(service => service.GetRequiredService<AuthClean>());
            builder
                .Services.AddOptions<MailOptions>()
                .Bind(builder.Configuration.GetSection("Email"))
                .Validate(
                    options =>
                        string.IsNullOrWhiteSpace(options.Host) is false
                        && options.Port is > 0 and <= 65535
                        && string.IsNullOrWhiteSpace(options.User) is false
                        && string.IsNullOrWhiteSpace(options.Password) is false
                        && string.IsNullOrWhiteSpace(options.FromAddress) is false,
                    "Incomplete email options."
                )
                .ValidateOnStart();
            builder.Services.AddSingleton(services =>
                RegistrationCodeMac.FromConfiguration(services.GetRequiredService<IConfiguration>())
                ?? throw new InvalidOperationException(
                    "Missing or invalid Auth:EmailCodeKey"
                )
            );
            builder.Services.AddTransient<IRegistrationEmailSender, StmpRegistrationEmailSender>(
                services =>
                    StmpRegistrationEmailSender.New(
                        services.GetRequiredService<IOptions<MailOptions>>().Value
                    )
            );
            builder.Services.AddScoped<RegistrationService>();

            WebApplication app = builder.Build();
            if (app.Environment.IsDevelopment())
                app.UseCors("LocalWebGL");
            app.UseWebSockets();

            _ = app.MapPost(
                CreateGuestRequest.Path,
                async Task<IResult> (
                    HttpContext context,
                    CreateGuestRequest request,
                    AuthService authService,
                    CancellationToken cancellationToken
                ) =>
                {
                    var result = await authService.CreateGuestAsync(
                        request.DisplayName,
                        cancellationToken
                    );

                    if (
                        result is Ok<CreateGuestResponse, CreateGuestError> ok
                        && ok.Value is CreateGuestResponse response
                    )
                    {
                        SetCookie(
                            context,
                            AuthGeneral.SessionCookieName,
                            response.CookieData.SessionToken,
                            response.CookieOptions()
                        );
                        return TypedResults.Ok(response);
                    }
                    else if (result is Err<CreateGuestResponse, CreateGuestError> err)
                    {
                        return err.Value switch
                        {
                            CreateGuestError.ConflictDisplayName conflict => TypedResults.Conflict(
                                conflict
                            ),
                            CreateGuestError.InvalidDisplayName invalid => TypedResults.BadRequest(
                                invalid
                            ),
                            CreateGuestError.DbError dbError => TypedResults.InternalServerError(
                                dbError
                            ),
                            _ => throw new NotImplementedException(),
                        };
                    }
                    throw new NotImplementedException();
                }
            );

            _ = app.MapPost(
                RestoreSessionRequest.Path,
                async Task<IResult> (
                    HttpContext context,
                    RestoreSessionRequest request,
                    AuthService authService,
                    CancellationToken cancellationToken
                ) =>
                {
                    string? rawToken = context.Request.Cookies[AuthGeneral.SessionCookieName];
                    if (string.IsNullOrWhiteSpace(rawToken))
                    {
                        DeleteCookie(
                            context,
                            AuthGeneral.SessionCookieName,
                            request.CookieOptions()
                        );
                        return TypedResults.Json(
                            RestoreSessionError.InvalidSessionToken.New(),
                            statusCode: StatusCodes.Status401Unauthorized
                        );
                    }

                    var result = await authService.RestoreSessionAsync(rawToken, cancellationToken);

                    if (result is Err<RestoreSessionResponse, RestoreSessionError>)
                    {
                        Log.Error(
                            $"{(result as Err<RestoreSessionResponse, RestoreSessionError>)!.Value}"
                        );
                    }

                    return result switch
                    {
                        Ok<RestoreSessionResponse, RestoreSessionError> ok
                            when ok.Value is RestoreSessionResponse response => (
                            (Func<IResult>)(
                                () =>
                                {
                                    SetCookie(
                                        context,
                                        AuthGeneral.SessionCookieName,
                                        response.CookieData.SessionToken,
                                        response.CookieOptions()
                                    );
                                    return TypedResults.Ok(response);
                                }
                            )
                        )(),
                        Err<RestoreSessionResponse, RestoreSessionError> err => err.Value switch
                        {
                            RestoreSessionError.InvalidSessionToken invalid => (
                                (Func<IResult>)(
                                    () =>
                                    {
                                        DeleteCookie(
                                            context,
                                            AuthGeneral.SessionCookieName,
                                            request.CookieOptions()
                                        );
                                        return TypedResults.Json(
                                            invalid,
                                            statusCode: StatusCodes.Status401Unauthorized
                                        );
                                    }
                                )
                            )(),
                            RestoreSessionError.DbError dbError => TypedResults.InternalServerError(
                                dbError
                            ),
                            _ => throw new NotImplementedException(),
                        },
                        _ => throw new NotImplementedException(),
                    };
                }
            );

            _ = app.MapPost(
                RegisteredLoginRequest.Path,
                async Task<IResult> (
                    HttpContext context,
                    RegisteredLoginRequest request,
                    AuthService authService,
                    CancellationToken cancellationToken
                ) =>
                {
                    string? cookie = context.Request.Cookies[AuthGeneral.SessionCookieName];
                    if (string.IsNullOrWhiteSpace(cookie))
                    {
                        DeleteCookie(
                            context,
                            AuthGeneral.SessionCookieName,
                            request.CookieOptions()
                        );
                        cookie = null;
                    }
                    var result = await authService.RegisteredLoginAsync(
                        request,
                        cookie,
                        cancellationToken
                    );

                    return result switch
                    {
                        Ok<RegisteredLoginResponse, RegisteredLoginError> ok
                            when ok.Value is RegisteredLoginResponse response => (
                            (Func<IResult>)(
                                () =>
                                {
                                    SetCookie(
                                        context,
                                        AuthGeneral.SessionCookieName,
                                        response.CookieData.SessionToken,
                                        response.CookieOptions()
                                    );
                                    return TypedResults.Ok(response);
                                }
                            )
                        )(),
                        Err<RegisteredLoginResponse, RegisteredLoginError> err => err.Value switch
                        {
                            RegisteredLoginError.AccountNotFound accountNotFound =>
                                TypedResults.Json(
                                    accountNotFound,
                                    statusCode: StatusCodes.Status401Unauthorized
                                ),
                            RegisteredLoginError.WrongPassword wrongPassword => TypedResults.Json(
                                wrongPassword,
                                statusCode: StatusCodes.Status401Unauthorized
                            ),
                            RegisteredLoginError.DbError dbError =>
                                TypedResults.InternalServerError(dbError),
                            _ => throw new NotImplementedException(),
                        },
                        _ => throw new NotImplementedException(),
                    };
                }
            );

            _ = app.MapPost(
                RegisterStartRequest.Path,
                async Task<IResult> (
                    RegisterStartRequest request,
                    RegistrationService registration,
                    CancellationToken cancellationToken
                ) =>
                {
                    var result = await registration.StartAsync(request, cancellationToken);
                    return result switch
                    {
                        Ok<RegisterStartResponse, RegisterStartError> ok
                            when ok.Value is RegisterStartResponse response => TypedResults.Ok(
                            ok.Value
                        ),
                        Err<RegisterStartResponse, RegisterStartError> err => err.Value switch
                        {
                            RegisterStartError.DbError dbError => TypedResults.InternalServerError(
                                dbError
                            ),
                            RegisterStartError.DeliveryUnavailable deliveryUnavailable =>
                                TypedResults.Json(
                                    deliveryUnavailable,
                                    statusCode: StatusCodes.Status503ServiceUnavailable
                                ),
                            RegisterStartError.InvalidInput invalidInput => TypedResults.Json(
                                invalidInput,
                                statusCode: StatusCodes.Status400BadRequest
                            ),
                            RegisterStartError.TooManyRequests tooManyRequests => TypedResults.Json(
                                tooManyRequests,
                                statusCode: StatusCodes.Status429TooManyRequests
                            ),
                            _ => throw new NotImplementedException(),
                        },
                        _ => throw new NotImplementedException(),
                    };
                }
            );

            _ = app.MapPost(
                RegisterVerifyRequest.Path,
                async Task<IResult> (
                    RegisterVerifyRequest request,
                    RegistrationService registration,
                    CancellationToken cancellationToken
                ) =>
                {
                    var result = await registration.RegisterVerifyAsync(request, cancellationToken);
                    return result switch
                    {
                        Ok<RegisterVerifyResponse, RegisterVerifyError> ok
                            when ok.Value is RegisterVerifyResponse response => TypedResults.Ok(response),
                        Err<RegisterVerifyResponse, RegisterVerifyError> err => err.Value switch
                        {
                            RegisterVerifyError.InvalidCode invalidCode => TypedResults.Json(
                                invalidCode,
                                statusCode: StatusCodes.Status400BadRequest
                            ),
                            RegisterVerifyError.UsernameTaken usernameTaken => TypedResults.Json(
                                usernameTaken,
                                statusCode: StatusCodes.Status400BadRequest
                            ),
                            RegisterVerifyError.EmailTaken emailTaken => TypedResults.Json(
                                emailTaken,
                                statusCode: StatusCodes.Status400BadRequest
                            ),
                            RegisterVerifyError.DbError dbError => TypedResults.InternalServerError(
                                dbError
                            ),
                            _ => throw new NotImplementedException(),
                        },
                        _ => throw new NotImplementedException(),
                    };
                }
            ).RequireRateLimiting("register-verify");

            _ = app.MapGet(
                "/ws",
                async (
                    HttpContext context,
                    GameServer gameServer,
                    CancellationToken cancellationToken
                ) =>
                {
                    if (context.WebSockets.IsWebSocketRequest)
                    {
                        CancellationToken stoppingToken = app.Lifetime.ApplicationStopping;
                        CancellationToken connectionToken = CancellationTokenSource
                            .CreateLinkedTokenSource(cancellationToken, stoppingToken)
                            .Token;
                        await gameServer.HandleClientAsync(context, connectionToken, stoppingToken);
                    }
                    else
                    {
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    }
                }
            );

            Log.Information($"MistForest referee listening on ws://0.0.0.0:{ServerConfig.Port}/ws");
            app.Run($"http://0.0.0.0:{ServerConfig.Port}");

            File.WriteAllText(
                Path.Combine(_projectDir.ConfigDir, "server.toml"),
                TomlSerializer.Serialize(
                    ServerConfig,
                    options: new TomlSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                    }
                )
            );
        }

        private static bool IsLocalWebGLOrigin(string origin)
        {
            if (
                !Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri)
                || uri.Scheme != Uri.UriSchemeHttp
            )
                return false;

            return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || IPAddress.TryParse(uri.Host, out IPAddress? address)
                    && IPAddress.IsLoopback(address);
        }

        static void SetCookie(
            HttpContext context,
            string cookieName,
            string value,
            CookieOptionsAdapter options
        )
        {
            context.Response.Cookies.Append(cookieName, value, options.IntoCookieOptions());
        }

        static void DeleteCookie(
            HttpContext context,
            string cookieName,
            CookieOptionsAdapter options
        )
        {
            context.Response.Cookies.Delete(cookieName, options.IntoCookieOptions());
        }
    }
}
