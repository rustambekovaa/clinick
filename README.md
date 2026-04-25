# АИС «Клиника» — дипломный проект (macOS)

Автоматизированная информационная система управления деятельностью медицинской клиники.

**Стек:** C# 12 / .NET 8 / **Avalonia UI** (кроссплатформенный аналог WPF) /
**MS SQL Server 2022 в Docker** / Entity Framework Core 8.

**Архитектура** — Clean Architecture (4 слоя):

```
ClinicApp.Domain     →  сущности, перечисления, интерфейсы (без зависимостей)
ClinicApp.Data       →  EF Core DbContext, репозитории, Unit of Work
ClinicApp.Business   →  сервисы с бизнес-правилами и валидацией
ClinicApp.UI         →  Avalonia-приложение, окна, презентационный слой
```

Зависимости направлены внутрь: `UI → Business → Data → Domain`.

> **Почему Avalonia, а не WPF.** WPF — Windows-only. Avalonia — это практически
> «WPF для всех ОС»: такой же XAML, те же концепции (биндинги, стили, ресурсы,
> MVVM). Работает на macOS (Intel и Apple Silicon), Linux, Windows, без изменений
> в бизнес-логике. На защите говоришь «использован кроссплатформенный UI-фреймворк
> Avalonia на основе того же подхода, что и WPF» — это плюс проекту.

---

## 1. Что нужно установить (для macOS)

Открой Terminal (⌘+Space → `terminal` → Enter). Все команды ниже выполняются в нём.

### Шаг 1. Homebrew (менеджер пакетов macOS)
Если не установлен, вставь в терминал одну строку и нажми Enter:

```bash
/bin/bash -c "$(curl -fsSL https://raw.githubusercontent.com/Homebrew/install/HEAD/install.sh)"
```

Проверка:
```bash
brew --version
```

### Шаг 2. .NET 8 SDK
```bash
brew install --cask dotnet-sdk
```
Проверка:
```bash
dotnet --version   # должно показать 8.0.x
```

### Шаг 3. Docker Desktop
SQL Server нативно под macOS не ставится — он работает в Docker-контейнере.

1. Скачай Docker Desktop с https://www.docker.com/products/docker-desktop/
   (выбери версию для своего процессора: **Apple Silicon** для M1/M2/M3 или **Intel**).
2. Установи (перетащи в Applications), запусти, подожди, пока значок кита
   в строке меню не станет «готов».
3. Проверка:
   ```bash
   docker --version
   docker compose version
   ```

### Шаг 4. Azure Data Studio (аналог SSMS для macOS)
Инструмент для просмотра и редактирования БД:
```bash
brew install --cask azure-data-studio
```
(альтернатива — бесплатный DBeaver Community: `brew install --cask dbeaver-community`.)

### Шаг 5. VS Code + расширение C# Dev Kit
1. Если VS Code не установлен:
   ```bash
   brew install --cask visual-studio-code
   ```
2. Запусти VS Code, открой вкладку Extensions (⌘⇧X) и поставь:
   - **C# Dev Kit** (Microsoft) — основное расширение;
   - **C#** (ставится автоматически вместе с Dev Kit);
   - **Avalonia for VSCode** (Avalonia Team) — подсветка и IntelliSense для `.axaml`.

### Шаг 6. EF Core CLI
Инструмент для миграций:
```bash
dotnet tool install --global dotnet-ef
```
Добавь `~/.dotnet/tools` в PATH (для zsh — по умолчанию в macOS):
```bash
echo 'export PATH="$PATH:$HOME/.dotnet/tools"' >> ~/.zshrc
source ~/.zshrc
```
Проверка:
```bash
dotnet ef --version
```

---

## 2. Запуск проекта

### 2.1. Поднять SQL Server в Docker
В корне проекта уже лежит `docker-compose.yml`. Из папки `ClinicApp`:

```bash
cd ClinicApp
docker compose up -d
```

Проверь, что контейнер запустился:
```bash
docker ps
```
Должна быть строка `clinic-sqlserver … Up … 0.0.0.0:1433->1433/tcp`.

> **Важно для Apple Silicon (M1/M2/M3).** Если SQL Server падает или тормозит,
> открой `docker-compose.yml` и закомментируй строку `image: mcr.microsoft.com/mssql/server:2022-latest`,
> а строчку с `azure-sql-edge` — раскомментируй. Это нативный arm64-образ.
> Затем `docker compose down && docker compose up -d`.

### 2.2. Восстановить пакеты и собрать
```bash
dotnet restore
dotnet build
```

### 2.3. Создать и применить миграцию
```bash
dotnet ef migrations add InitialCreate \
    --project src/ClinicApp.Data \
    --startup-project src/ClinicApp.UI

dotnet ef database update \
    --project src/ClinicApp.Data \
    --startup-project src/ClinicApp.UI
```
(Приложение и само применит миграции при старте — см. `App.axaml.cs`.)

### 2.4. Запустить приложение
```bash
dotnet run --project src/ClinicApp.UI
```

Откроется окно входа:
- **Логин:** `admin`
- **Пароль:** `admin123`

---

## 3. Строка подключения

Лежит в `src/ClinicApp.UI/appsettings.json`:

```
Server=localhost,1433;Database=ClinicDb;User Id=sa;Password=YourStrong!Pass123;TrustServerCertificate=True;Encrypt=False;
```

Пароль `YourStrong!Pass123` задан также в `docker-compose.yml` (`MSSQL_SA_PASSWORD`).
Если меняешь его в одном месте — поменяй и в другом.

---

## 4. Структура проекта

```
ClinicApp/
├── ClinicApp.sln
├── docker-compose.yml                     ← SQL Server в Docker
├── README.md                              ← этот файл
├── docs/
│   ├── Пояснительная_записка.docx         ← диплом, пояснительная записка
│   └── ER-диаграмма.md
└── src/
    ├── ClinicApp.Domain/                  ← СЛОЙ DOMAIN
    │   ├── Entities/                      ← User, Patient, Doctor, MedicalService,
    │   │                                    Appointment, Visit, BaseEntity
    │   ├── Enums/                         ← UserRole, Gender, AppointmentStatus
    │   └── Interfaces/                    ← IRepository<T>, IUnitOfWork
    │
    ├── ClinicApp.Data/                    ← СЛОЙ DATA ACCESS
    │   ├── ClinicDbContext.cs             ← DbContext EF Core + seed данных
    │   ├── Configurations/                ← Fluent API настройки таблиц
    │   ├── Repositories/Repository.cs     ← обобщённый репозиторий
    │   └── UnitOfWork.cs
    │
    ├── ClinicApp.Business/                ← СЛОЙ BUSINESS LOGIC
    │   ├── Exceptions/                    ← BusinessException, NotFoundException
    │   └── Services/
    │       ├── AuthService.cs             ← вход, регистрация, смена пароля
    │       ├── PatientService.cs          ← CRUD пациентов + валидация
    │       ├── DoctorService.cs
    │       └── AppointmentService.cs      ← проверка пересечения слотов
    │
    └── ClinicApp.UI/                      ← СЛОЙ PRESENTATION (Avalonia)
        ├── Program.cs                     ← точка входа
        ├── App.axaml / App.axaml.cs       ← DI, миграции
        ├── appsettings.json               ← строка подключения
        ├── MainWindow.axaml               ← главное окно с меню
        ├── Helpers/                       ← UserSession, MessageBox
        └── Views/
            ├── LoginWindow.axaml          ← вход
            └── PatientEditWindow.axaml    ← форма пациента (пример CRUD)
```

---

## 5. Полный порядок команд (шпаргалка)

```bash
# Один раз:
brew install --cask dotnet-sdk
brew install --cask docker
brew install --cask visual-studio-code
brew install --cask azure-data-studio
dotnet tool install --global dotnet-ef

# Запуск БД:
cd ClinicApp
docker compose up -d

# Сборка и миграции (первый раз):
dotnet restore
dotnet build
dotnet ef migrations add InitialCreate --project src/ClinicApp.Data --startup-project src/ClinicApp.UI
dotnet ef database update --project src/ClinicApp.Data --startup-project src/ClinicApp.UI

# Запуск:
dotnet run --project src/ClinicApp.UI

# Остановить БД (когда не нужна):
docker compose down
```

---

## 6. Почему такой стек (для защиты)

**Avalonia вместо WPF** — WPF работает только под Windows. Avalonia — проверенный
кроссплатформенный фреймворк (JetBrains Rider, например, построен на нём). Использует
тот же XAML-подход, ту же философию MVVM, те же биндинги. Для диплома это сильный
плюс: «приложение собирается и работает на Windows, macOS и Linux».

**Clean Architecture** — разделение на слои даёт тестируемость, заменимость,
соответствие принципу SRP. Показывает зрелый подход к проектированию ПО.

**Entity Framework Core** — стандарт индустрии для .NET, миграции Code First,
безопасность от SQL-инъекций через параметризованные запросы.

**MS SQL Server в Docker** — формально требование «MS SQL Server» выполнено,
при этом не требуется Windows-машины. Docker — стандартный подход в корпоративной
разработке и у студентов в портфолио смотрится хорошо.

**BCrypt** — криптостойкое хранение паролей (адаптивный хеш с солью), соответствует
OWASP Password Storage Cheat Sheet.
