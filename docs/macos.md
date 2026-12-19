# Запуск на macOS

## Подготовка

Установите .NET 10 SDK для своей архитектуры. На Mac с Apple Silicon выберите Arm64, на Mac с Intel — x64. Установщики доступны на [сайте Microsoft](https://dotnet.microsoft.com/download/dotnet/10.0).

В Терминале проверьте установку командой `dotnet --list-sdks`. В списке должна быть версия 10.0. Для загрузки пакетов при первом запуске нужен доступ к nuget.org.

## Запуск

1. Скачайте проект или клонируйте репозиторий и перейдите в каталог с README.md.
2. Запустите файл Start-Pharmacy.command из Finder или выполните в Терминале `./Start-Pharmacy.command`.
3. Дождитесь сборки и открытия каталога в браузере.

Если файл после распаковки не имеет права на запуск, проверьте его содержимое и выполните `chmod +x Start-Pharmacy.command`. Можно запустить проверенный скрипт командой `bash Start-Pharmacy.command`.

Адрес каталога — http://localhost:5186/. Для входа откройте http://localhost:5186/staff/login. Логин `staff`, пароль хранится локально в файле `.local/staff-password`. Посмотреть его можно командой `cat .local/staff-password`.

База SQLite находится в `.local/pharmacy.db`. Каталог `.local` исключён из Git. Пароль создаётся при первом запуске и сохраняется для последующих входов. Если база уже существует, восстановите соответствующий файл пароля из своей резервной копии.

Остановите сервер сочетанием Ctrl+C в Терминале. При занятом порте можно запустить `PHARMACY_PORT=5188 ./Start-Pharmacy.command`. Переменная `PHARMACY_OPEN_BROWSER=0` отключает открытие браузера.

## Проверки

```bash
dotnet restore sources/Pharmacy.slnx --configfile NuGet.Config
dotnet build sources/Pharmacy.slnx -c Release --no-restore
dotnet test sources/Pharmacy.slnx -c Release --no-build
```

Тест PostgreSQL выполняется при заданной строке ConnectionStrings__PostgresTest для отдельной тестовой базы. Без неё тест пропускается. Для серверного режима PostgreSQL см. README.md.
