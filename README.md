# FragTracker

Екзаменаційна робота IT STEP з DevOps. Україномовний реєстр гравців CS2 і Dota 2: CRUD, пошук за нікнеймом, незалежні фільтри за грою та командою, рейтинг і статистика.

## Запуск

Потрібні .NET SDK 8 та Microsoft SQL Server. Можна запустити SQL і сайт через `docker compose` (подробиці в [інструкції DevOps](docs/devops.md)) або підключитися до наявного локального SQL Server. Паролі/токени задавайте тільки локально або через сховище секретів.

```powershell
# Перед запуском задайте ConnectionStrings__DefaultConnection у своєму середовищі.
$env:Tournament__Name = 'FragTracker Championship'
$env:Server__Environment = 'Локальне навчання'
dotnet restore FragTracker.csproj --locked-mode
dotnet run --project FragTracker.csproj --no-launch-profile --urls http://127.0.0.1:5082
```

У `ConnectionStrings__DefaultConnection` задайте локальні сервер, БД та облікові дані SQL. Не додавайте їх до Git. `Steam__WebHookToken` необов’язковий: якщо він установлений, сторінка показує тільки `Steam Token: [ПРИХОВАНО]`, а без нього — `Синхронізацію зі Steam вимкнено`. Зовнішню синхронізацію зі Steam цей навчальний проєкт не виконує.

EF Core застосовує міграції під час запуску. На відміну від попередньої версії, база не видаляється. Початкова міграція створює нову таблицю або приймає сумісну таблицю `dbo.Players`, що існувала до міграцій. Зробіть резервну копію перед оновленням наявної бази. У старій публічній історії були демонстраційні значення паролів; якщо їх десь повторно використовували, їх треба змінити.

## DevOps

- [Docker, Minikube, GitHub Actions і контрольні команди](docs/devops.md).
- `/health/live` — стан процесу; `/health/ready` — стан зв’язку з SQL.
- Лабораторія не має облікових записів: не відкривайте адміністративні операції в публічну мережу.

## Перевірки

```bash
dotnet restore tests/FragTracker.Tests/FragTracker.Tests.csproj --locked-mode
dotnet test tests/FragTracker.Tests/FragTracker.Tests.csproj -c Release --no-restore
```

Дивіться [докази локального запуску](Screenshots/README.md). Локальний SQL Server не є доказом Kubernetes, а готовий workflow не є доказом публікації в Docker Hub.

## Стан Docker, Minikube та CI/CD

[GitHub Actions #9](https://github.com/Ewwwgg/FragTracker/actions/runs/50558115922) не запустив `build-test`: GitHub повідомляє про блокування облікового запису через проблему білінгу. `docker-hub` пропущено, образ не опубліковано, повідомлення Telegram не надсилалося. У доступному середовищі немає Docker і Minikube, тому запуск контейнера, CRUD у кластері та відновлення Pod не підтверджено. [Скриншоти](Screenshots/) стосуються лише локальних перевірок із реальним SQL Server.
