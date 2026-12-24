#!/bin/bash
set -euo pipefail

if [ "$(uname -s)" != "Darwin" ]; then
    echo "Этот файл предназначен для macOS. Для Windows используйте инструкции в README.md." >&2
    exit 1
fi

ROOT="$(cd "$(dirname "$0")" && pwd)"
cd "$ROOT"

if ! command -v dotnet >/dev/null 2>&1; then
    for candidate in /usr/local/share/dotnet/dotnet "$HOME/.dotnet/dotnet"; do
        if [ -x "$candidate" ]; then
            export DOTNET_ROOT="$(dirname "$candidate")"
            export PATH="$DOTNET_ROOT:$PATH"
            break
        fi
    done
fi

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Установите .NET 10 SDK для вашего Mac." >&2
    echo "https://dotnet.microsoft.com/download/dotnet/10.0" >&2
    exit 1
fi

if ! SDK_VERSION="$(dotnet --version 2>/dev/null)"; then
    echo "Не найден совместимый .NET 10 SDK. Проверьте dotnet --list-sdks." >&2
    exit 1
fi

case "$SDK_VERSION" in
    10.*) ;;
    *) echo "Для проекта нужен .NET 10 SDK, найден $SDK_VERSION." >&2; exit 1 ;;
esac

PORT="${PHARMACY_PORT:-5186}"
if ! [[ "$PORT" =~ ^[0-9]{1,5}$ ]]; then
    echo "PHARMACY_PORT должен быть числом от 1024 до 65535." >&2
    exit 1
fi
PORT="$((10#$PORT))"
if (( PORT < 1024 || PORT > 65535 )); then
    echo "PHARMACY_PORT должен быть числом от 1024 до 65535." >&2
    exit 1
fi
if command -v lsof >/dev/null 2>&1 && lsof -nP -iTCP:"$PORT" -sTCP:LISTEN >/dev/null 2>&1; then
    echo "Порт $PORT занят. Укажите другой через PHARMACY_PORT." >&2
    exit 1
fi

echo "Восстанавливаю пакеты и собираю проект с SDK $SDK_VERSION."
dotnet restore "$ROOT/sources/Pharmacy.slnx" --configfile "$ROOT/NuGet.Config"
dotnet build "$ROOT/sources/Pharmacy.Web/Pharmacy.Web.csproj" -c Release --no-restore

umask 077
DATA_DIR="$ROOT/.local"
PASSWORD_FILE="$DATA_DIR/staff-password"
mkdir -p "$DATA_DIR"

if [ ! -f "$PASSWORD_FILE" ]; then
    if [ -e "$DATA_DIR/pharmacy.db" ]; then
        echo "База уже существует, а файл пароля отсутствует. Восстановите файл пароля перед запуском." >&2
        exit 1
    fi
    if ! command -v openssl >/dev/null 2>&1; then
        echo "Для создания локального пароля нужна команда openssl." >&2
        exit 1
    fi
    RANDOM_PART="$(openssl rand -hex 16)"
    printf 'MacDemo!A1%s\n' "$RANDOM_PART" > "$PASSWORD_FILE"
fi

IFS= read -r STAFF_PASSWORD < "$PASSWORD_FILE" || true
if [ -z "$STAFF_PASSWORD" ]; then
    echo "Файл $PASSWORD_FILE пуст." >&2
    exit 1
fi

unset ConnectionStrings__Pharmacy
# Кавычки сохраняют пробелы и точки с запятой в пути SQLite.
SQLITE_PATH="$DATA_DIR/pharmacy.db"
SQLITE_PATH="${SQLITE_PATH//\"/\"\"}"
export ConnectionStrings__Local="Data Source=\"$SQLITE_PATH\""
export DOTNET_ENVIRONMENT=Development
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS="http://localhost:$PORT"
export Staff__Username=staff
export Staff__Password="$STAFF_PASSWORD"
URL="http://localhost:$PORT/"

echo "Каталог: $URL"
echo "Вход сотрудника: ${URL}staff/login"
echo "Логин: staff"
echo "Пароль хранится в $PASSWORD_FILE"
echo "Для остановки нажмите Ctrl+C."

if [ "${PHARMACY_OPEN_BROWSER:-1}" = "1" ]; then
    SERVER_PID=$$
    (
        for attempt in {1..90}; do
            kill -0 "$SERVER_PID" 2>/dev/null || exit 0
            if curl --noproxy '*' -fsS --max-time 1 "$URL" >/dev/null 2>&1; then
                open "$URL" || true
                exit 0
            fi
            sleep 1
        done
    ) &
fi

cd "$ROOT/sources/Pharmacy.Web"
exec dotnet "$ROOT/sources/Pharmacy.Web/bin/Release/net10.0/Pharmacy.Web.dll"
