using System;

namespace MistForestCore.Utils
{
    public abstract class Result<T, E>
    {
        public Result<U, E> Map<U>(Func<T, U> mapper)
        {
            return this switch
            {
                Ok<T, E> ok => new Ok<U, E>(mapper(ok.Value)),
                Err<T, E> err => new Err<U, E>(err.Value),
                _ => throw new NotImplementedException(),
            };
        }

        public Result<T, F> MapErr<F>(Func<E, F> mapper)
        {
            return this switch
            {
                Ok<T, E> ok => new Ok<T, F>(ok.Value),
                Err<T, E> err => new Err<T, F>(mapper(err.Value)),
                _ => throw new NotImplementedException(),
            };
        }
    }

    public sealed class Ok<T, E> : Result<T, E>
    {
        public T Value { get; set; }

        public Ok(T value)
        {
            Value = value;
        }
    }

    public sealed class Err<T, E> : Result<T, E>
    {
        public E Value { get; set; }

        public Err(E value)
        {
            Value = value;
        }
    }

    public abstract class Error { }

    public struct UnitType { }
}
