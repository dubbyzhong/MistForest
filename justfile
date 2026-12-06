db_host := "localhost"
db_port := "5432"
db_name := "mist-forest"
db_user := "postgres"
server_path := "server/MistForest.Server"
contexts := "AuthDbContext"

prepare-server:
    #!/usr/bin/env bash
    set -e
    read -p "input Host: " MAIL_HOST
    read -p "input Port: " MAIL_PORT
    read -p "input User: " MAIL_USER
    read -s -p "input Password: " MAIL_PASS
    echo ""
    read -p "input From: " MAIL_FROM_ADDRESS
    dotnet user-secrets set --project {{ server_path }} \
        "Auth:EmailCodeKey" "$(openssl rand -base64 32 | tr -d '\n')"
    dotnet user-secrets set --project {{ server_path }} \
        "Email:Host" "${MAIL_HOST}"
    dotnet user-secrets set --project {{ server_path }} \
        "Email:Port" "${MAIL_PORT}"
    dotnet user-secrets set --project {{ server_path }} \
        "Email:User" "${MAIL_USER}"
    dotnet user-secrets set --project {{ server_path }} \
        "Email:Password" "${MAIL_PASS}"
    dotnet user-secrets set --project {{ server_path }} \
        "Email:FromAddress" "${MAIL_FROM_ADDRESS}"

set-db-pass:
    #!/usr/bin/env bash
    set -e
    read -s -p "input password: " DB_PASS
    echo ""
    dotnet user-secrets set --project {{ server_path }} \
        "ConnectionStrings:AuthDatabase" "Host={{ db_host }};Port={{ db_port }};Username={{ db_user }};Password=${DB_PASS};Database={{ db_name }};"
    echo "set password successfully! "

set-db-pass-plain pass:
    dotnet user-secrets set --project {{ server_path }} \
        "ConnectionStrings:AuthDatabase" "Host={{ db_host }};Port={{ db_port }};Username={{ db_user }};Password={{ pass }};Database={{ db_name }};"
    echo "set password successfully! "

run-server:
    #!/usr/bin/env bash
    export DOTNET_ENVIRONMENT=Development
    cd {{ server_path }}
    dotnet run

ef-migrate-add name:
    #!/usr/bin/env bash
    set -e
    export DOTNET_ENVIRONMENT=Development
    cd {{ server_path }}
    echo "choose context:"
    select context in {{ contexts }}; do
        if [[ -n "${context}" ]]; then 
            echo "generate migration for ${context} with {{ name }}"
            dotnet ef migrations add "{{ name }}" --context "${context}"
            break
        else
            echo "choose context failed"
        fi
    done

ef-update:
    #!/usr/bin/env bash
    function update() {
        echo "update database for ${1}"
        dotnet ef database update --context "${1}"
    }

    function delete-element() {
        local target=${1}
        shift
        local result=()
        for element in "${@}"; do
            if [[ "${element}" != "${target}" ]]; then
                result+=("${element}")
            fi
        done

        echo "${result[@]}"
    }

    set -e
    export DOTNET_ENVIRONMENT=Development
    cd {{ server_path }}
    read -ra context_arr <<< "{{ contexts }}"
    while true; do
        select context in "${context_arr[@]}" "all" "exit"; do
            if [[ "${context}" == "all" ]]; then
                for context in "${context_arr[@]}"; do
                    update "${context}"
                done
                break 2
            elif [[ "${context}" == "exit" ]]; then
                break 2
            elif [[ "${context}" ]]; then
                update "${context}"
                context_arr=($(delete-element "${context}" "${context_arr[@]}"))
                if [[ "${#context_arr[@]}" == 0 ]]; then
                    echo "all contexts updated"
                    break 2
                fi
                continue 2
            else
                echo "choose context failed"
            fi
        done
        break
    done
