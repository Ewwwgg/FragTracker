# Docker, Minikube, CI/CD

Опис нижче — відтворювані інструкції, а не доказ запуску кластера чи публікації образу. Хмарне середовище розробки не мало Docker, Docker socket, Minikube чи доступного runtime для контейнерів. Скриншоти цих кроків можна робити лише після реального запуску.

## Локальний Docker Compose

Потрібні Linux x86-64 контейнери (наприклад, запущений Docker Desktop на Windows), Docker Compose v2, достатньо пам'яті й згода з [ліцензією Microsoft SQL Server Developer](https://learn.microsoft.com/sql/linux/quickstart-install-connect-docker). Тариф Developer призначений для розробки і тестів. Docker Compose запускає `sql` і `app`; лише вебпорт відкритий на loopback, а SQL доступний застосунку за DNS-іменем `sql`. Іменований volume зберігає дані між перезапусками.

У новій сесії PowerShell 5.1/7 з кореня проєкту:

```powershell
$secret = Read-Host 'Новий навчальний пароль SQL' -AsSecureString
try {
    $env:FRAGTRACKER_SQL_PASSWORD = [System.Net.NetworkCredential]::new('', $secret).Password
    docker compose up -d --build
    if ($LASTEXITCODE -ne 0) { throw 'Docker Compose startup failed.' }
    docker compose ps
    Invoke-RestMethod http://127.0.0.1:8080/health/ready
}
finally {
    Remove-Item Env:FRAGTRACKER_SQL_PASSWORD -ErrorAction SilentlyContinue
    Remove-Variable secret -ErrorAction SilentlyContinue
}
```

Введіть надійний пароль щонайменше з 16 символів, що містить цифри, великі й малі латинські літери та `_`; уникайте крапки з комою та лапок, оскільки демо передає його у рядку підключення. Повторне створення контейнерів із наявним volume потребує того самого пароля або окремої ротації в SQL; зміна лише змінної не оновлює наявну БД. За потреби задайте цей пароль повторно в окремій сесії для команд Compose. Не друкуйте середовище, `docker compose config` із реальними значеннями або секрет в аргументах команд. `TrustServerCertificate=True` дозволений тут лише для ізольованого демо з локальним SQL; для зовнішнього SQL перевіряйте належний TLS-сертифікат.

## Minikube: окремий профіль і namespace

Потрібні Docker із Linux-контейнерами, Minikube, kubectl, PowerShell, близько 6 ГБ пам'яті для кластера. [SQL Server Linux image підтримує x86-64](https://learn.microsoft.com/sql/linux/containers/deploy). У корені проєкту після ознайомлення з ліцензією:

```powershell
.\scripts\minikube.ps1 -AcceptSqlDeveloperEula
```

Скрипт працює в профілі `fragtracker` і namespace `fragtracker`. Він генерує пароль SQL, випадковий демонстраційний Steam-токен і Kubernetes Secret лише при першому запуску, передає значення в stdin і не створює файл із секретом. Зберігайте Secret разом із PVC: видалення тільки Secret створить розбіжність пароля і збереженої БД. Доступ до Secrets у навчальному кластері має бути обмежений; це не production-сховище ключів. Для доступу застосунку SQL використовує DNS **sql-db-service.fragtracker.svc.cluster.local** (ClusterIP, порт 1433); ззовні SQL порт не відкривається. Файли за призначенням:

- `k8s/namespace.yaml` — ізоляція від інших вправ;
- `k8s/config.yaml` — назва турніру й середовище, без секретів;
- `k8s/mssql.yaml` — Deployment SQL Server, ClusterIP, PVC та SQL startup/readiness;
- `k8s/app.yaml` — непривілейований вебконтейнер, NodePort 30080, `/health/live` і `/health/ready`.

У разі успішного rollout:

```powershell
kubectl --context=fragtracker -n fragtracker get pods,services,pvc
kubectl --context=fragtracker -n fragtracker get configmap,secret
minikube -p fragtracker service fragtracker-web-service -n fragtracker --url
```

У Windows/WSL2 за Docker driver остання команда може відкривати тимчасовий тунель; тримайте це вікно відкритим. Альтернатива для локального браузера: `kubectl --context=fragtracker -n fragtracker port-forward svc/fragtracker-web-service 8080:8080`, потім `http://127.0.0.1:8080`. У браузері перевірте створення гравця, пошук і оновлення запису. На сторінці стану сервера перевірте назву турніру та середовище з ConfigMap, а також поле Steam-токена з маскою замість значення. Steam-інтеграція не викликається: це лише тестовий секрет. Для підтвердження доступу застосунку до БД покажіть `/health/ready`, а не тільки стан Pod. На знімках Secret показуйте лише назву і кількість ключів, не `kubectl get secret -o yaml`, decoded values чи змінні середовища. Без потреби не переглядайте всі логи та не очищайте весь кластер. `minikube stop -p fragtracker` зупиняє вправу без видалення PVC.

За наявності вже опублікованого публічного образу можна запустити той самий сценарій з `-DockerHubImage <namespace>/fragtracker:v<run-number>`. Використовуйте тільки перевірений тег із успішного workflow, не вигаданий номер.

## GitHub Actions, Docker Hub, Telegram

Файл `.github/workflows/ci.yml` виконує restore, Release build, тести й Docker build. Після успішного CI для `main` можна публікувати `<Docker Hub namespace>/fragtracker:v<github.run_number>`: у Settings → Secrets and variables → Actions додайте `DOCKERHUB_USERNAME`, `DOCKERHUB_TOKEN` (обмежений токен публікації). Без них запуск чесно повідомляє про пропуск публікації; PR не отримує секретів і не завантажує образ. Docker Hub repo й права на push має підготувати власник. Напис про успіх у тестах не є публікацією: перевіряйте журнал `docker push` і фактичний версійний тег.

За згодою власника, опційні `TELEGRAM_BOT_TOKEN` і `TELEGRAM_CHAT_ID` увімкнуть коротке повідомлення тільки після підтвердженого push. Без них CI працює без Telegram. Не розкривайте ключ бота, ID чату, токен Docker Hub або реальні SQL-паролі у звіті.

Поточні конфігураційні файли не містять паролів. Якщо старий демонстраційний пароль з історії репозиторію коли-небудь використовувався поза цією вправою, його потрібно відкликати або замінити. Минулу історію не переписано.
