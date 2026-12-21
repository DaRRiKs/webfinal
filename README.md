# Carbon Inventory API

Сервис учёта выбросов CO₂ для компании. Сотрудники вносят данные о расходе топлива и энергии по объектам («завод сжёг 2000 л дизеля»), сервис пересчитывает их в тонны CO₂-эквивалента и строит квартальный отчёт. Утверждённый отчёт блокируется от изменений.

Билет №20, группа 4.

## Цель и задача

Многие компании считают углеродный след в Excel: коэффициенты копируются вручную, задним числом меняются уже сданные цифры, сводные отчёты собираются руками. Сервис хранит всё в одном месте, считает выбросы автоматически и не даёт изменить утверждённый квартал.

**Для кого:** экологи, энергетики и ESG-аналитики предприятий.

## Функции

1. Справочник объектов учёта (завод, офис, автопарк): создание, просмотр, изменение, удаление.
2. Справочник коэффициентов выбросов: сколько кг CO₂ даёт единица (литр, кВт·ч, Гкал) и к какому Scope относится.
3. Отчётные периоды (год + квартал).
4. Записи о деятельности: объект, коэффициент, период, количество. Выбросы считаются автоматически.
5. Отчёт по периоду: итог в тоннах CO₂, разбивка по Scope 1/2/3 и по объектам с долями в процентах.
6. Утверждение периода: после него записи периода нельзя создавать, менять и удалять.

## Предметная область

- **CO₂-эквивалент** — единица, к которой приводят все парниковые газы, чтобы их можно было складывать.
- **Scope 1** — прямые выбросы (своё топливо), **Scope 2** — покупная энергия, **Scope 3** — прочее (командировки, отходы).
- **Формула:** `выбросы (т) = количество × коэффициент (кг/ед.) / 1000`. Пример: 2000 л × 2,687 / 1000 = 5,374 т.

## Почему ASP.NET Core

| Технология | Зачем |
|---|---|
| ASP.NET Core (C#, .NET 10) | Строгая типизация и тип `decimal` для точных расчётов; встроены DI, валидация, обработка ошибок, Swagger. В Go нет встроенного десятичного типа и ORM с миграциями такого уровня, многое пришлось бы писать вручную |
| PostgreSQL 16 | Надёжная реляционная СУБД: внешние ключи, уникальные индексы, точный тип `numeric` |
| Entity Framework Core | Работа с БД через C#-классы, схема создаётся миграциями |
| Swagger | Документация и проверка API в браузере |
| xUnit + NSubstitute | Модульные тесты с подменой репозиториев |
| Docker Compose | Запуск API и БД одной командой |

## Архитектура

Один проект, разделённый на слои по папкам:

```mermaid
flowchart LR
    Client([Клиент / Swagger]) --> C[Controllers]
    C --> S[Services]
    S --> R[Repositories]
    R --> D[AppDbContext]
    D --> DB[(PostgreSQL)]
```

| Папка | Что делает |
|---|---|
| `Controllers/` | Принимают HTTP-запрос, вызывают сервис, возвращают ответ. Нет SQL и `DbContext` |
| `Services/` | Бизнес-логика: проверки, расчёт выбросов, блокировка утверждённых периодов, отчёт |
| `Repositories/` | Единственное место работы с БД через `AppDbContext` |
| `Data/` | `AppDbContext` (настройка таблиц), миграции, демо-данные |
| `Entities/` | Классы таблиц БД |
| `Dtos/` | Модели запросов и ответов с правилами валидации. Сущности наружу не отдаются |
| `Exceptions/` | `NotFoundException`, `ConflictException` и единый обработчик ошибок |

Зависимости передаются через конструктор по интерфейсам (`IFacilityService`, `IFacilityRepository`, …) и регистрируются в `Program.cs`. Вся работа с БД асинхронная, `CancellationToken` передаётся от контроллера до EF Core.

## Путь запроса

На примере `POST /api/activities` (создание записи):

1. **`ActivitiesController.Create`** получает JSON, превращённый в `ActivityRequest`. Атрибуты `[Required]` и `[Range]` проверяются автоматически; при ошибке сразу возвращается 400.
2. **`ActivityService.CreateAsync`** загружает объект, коэффициент и период через репозитории. Если чего-то нет — `NotFoundException` (404). Если период утверждён — `ConflictException` (409).
3. **`EmissionCalculator.ToTonnes`** считает тонны CO₂. В запись сохраняется использованный коэффициент (`FactorValueUsed`).
4. **`ActivityRepository.AddAsync`** добавляет запись в `AppDbContext` и вызывает `SaveChangesAsync`, после чего EF Core выполняет `INSERT` в PostgreSQL.
5. Контроллер возвращает **201 Created** с заголовком `Location: /api/activities/{id}`.

При ошибке исключение перехватывает **`GlobalExceptionHandler`**: он выбирает код (404/409/500), записывает событие в лог и возвращает ответ в формате ProblemDetails.

## Модель данных

```mermaid
erDiagram
    Facilities ||--o{ ActivityRecords : FacilityId
    EmissionFactors ||--o{ ActivityRecords : EmissionFactorId
    ReportingPeriods ||--o{ ActivityRecords : ReportingPeriodId

    Facilities {
        int Id PK
        string Name "уникальное"
        string City
    }
    EmissionFactors {
        int Id PK
        string Name "уникальное"
        string Unit
        decimal KgCo2ePerUnit
        int Scope "1-3"
        string Source "источник, если известен"
    }
    ReportingPeriods {
        int Id PK
        int Year "уникально с Quarter"
        int Quarter
        string Status "Draft / Approved"
        datetime ApprovedAt
    }
    ActivityRecords {
        int Id PK
        int FacilityId FK
        int EmissionFactorId FK
        int ReportingPeriodId FK
        decimal Quantity
        decimal FactorValueUsed
        decimal EmissionsTonnes
        string Comment
    }
```

Внешние ключи настроены с `Restrict`: объект, коэффициент или период, на которые есть записи, удалить нельзя.

**Почему в записи хранится `FactorValueUsed`.** Если позже коэффициент в справочнике изменят, уже посчитанные записи не изменятся задним числом: видно, по какому значению шёл расчёт. Пересчёт происходит только при изменении самой записи.

## Бизнес-правила

| Правило | Код при нарушении |
|---|---|
| Выбросы = количество × коэффициент / 1000 | — |
| Объект, коэффициент и период записи должны существовать | 404 |
| Записи утверждённого периода нельзя создавать, менять и удалять | 409 |
| Пустой период нельзя утвердить, утверждённый период нельзя удалить или утвердить повторно | 409 |
| Scope и единицу измерения используемого коэффициента нельзя изменить | 409 |
| Названия объектов и коэффициентов уникальны; период (год + квартал) уникален | 409 |
| Нельзя удалить объект или коэффициент, на которые есть записи, и период с записями | 409 |
| Количество и коэффициент больше нуля, Scope от 1 до 3, квартал от 1 до 4 | 400 |

## API

Swagger: `http://localhost:8080/swagger`.

| Метод | URL | Ответ | Ошибки |
|---|---|---|---|
| GET | `/api/facilities` | 200 | |
| GET | `/api/facilities/{id}` | 200 | 404 |
| POST | `/api/facilities` | 201 + Location | 400, 409 |
| PUT | `/api/facilities/{id}` | 200 | 400, 404, 409 |
| DELETE | `/api/facilities/{id}` | 204 | 404, 409 |
| GET, POST, PUT, DELETE | `/api/emission-factors`, `/api/emission-factors/{id}` | так же | так же |
| GET | `/api/reporting-periods` | 200 | |
| GET | `/api/reporting-periods/{id}` | 200 | 404 |
| POST | `/api/reporting-periods` | 201 + Location | 400, 409 |
| DELETE | `/api/reporting-periods/{id}` | 204 | 404, 409 |
| POST | `/api/reporting-periods/{id}/approve` | 200 | 404, 409 |
| GET | `/api/reporting-periods/{id}/report` | 200 | 404 |
| GET | `/api/reporting-periods/{id}/report.csv` | 200, файл CSV | 404 |
| GET | `/api/activities` | 200 + X-Total-Count | 400 |
| GET | `/api/activities/{id}` | 200 | 404 |
| POST | `/api/activities` | 201 + Location | 400, 404, 409 |
| PUT | `/api/activities/{id}` | 200 | 400, 404, 409 |
| DELETE | `/api/activities/{id}` | 204 | 404, 409 |

Любой запрос может вернуть 500 при непредвиденной ошибке; детали при этом пишутся только в лог.

Все ошибки возвращаются в едином формате ProblemDetails:

```json
{
  "title": "Конфликт",
  "status": 409,
  "detail": "Период 2026-Q3 утверждён, изменения запрещены",
  "instance": "/api/activities",
  "traceId": "00-7ae3c2b1..."
}
```

## Примеры запросов

Создать объект (201):

```bash
curl -i -X POST http://localhost:8080/api/facilities -H "Content-Type: application/json" \
  -d '{"name":"Котельная №2","city":"Караганда"}'
```
```
HTTP/1.1 201 Created
Location: http://localhost:8080/api/facilities/4
{"id":4,"name":"Котельная №2","city":"Караганда"}
```

Создать запись с расчётом (201): 2000 л дизеля в период 2026-Q4.

```bash
curl -X POST http://localhost:8080/api/activities -H "Content-Type: application/json" \
  -d '{"facilityId":3,"emissionFactorId":1,"reportingPeriodId":2,"quantity":2000}'
```
```json
{"id":10,"facilityName":"Автопарк","emissionFactorName":"Дизельное топливо","unit":"л","scope":1,
 "periodCode":"2026-Q4","quantity":2000,"factorValueUsed":2.6870,"emissionsTonnes":5.3740, "...": "..."}
```

Отчёт по периоду (200):

```bash
curl http://localhost:8080/api/reporting-periods/2/report
```
```json
{"periodCode":"2026-Q4","status":"Draft","totalTonnes":909.382,"recordCount":4,
 "byScope":[{"scope":1,"tonnes":348.142,"sharePercent":38.283},{"scope":2,"tonnes":561.240,"sharePercent":61.717},
            {"scope":3,"tonnes":0,"sharePercent":0}],
 "byFacility":[{"facility":"Завод «Северный»","tonnes":805.440,"sharePercent":88.570}, "..."]}
```

Скачать тот же отчёт в CSV (итог, Scope и объекты):

```bash
curl -f http://localhost:8080/api/reporting-periods/2/report.csv -o report-2026-Q4.csv
```

CSV использует UTF-8 с BOM, запятые между полями и точку в десятичных числах.

Изменение в утверждённом периоде (409):

```bash
curl -X DELETE http://localhost:8080/api/activities/1
```
```json
{"title":"Конфликт","status":409,"detail":"Период 2026-Q3 утверждён, изменения запрещены"}
```

Фильтрация и пагинация записей (200):

```bash
curl -i 'http://localhost:8080/api/activities?periodId=2&facilityId=1&scope=2&page=1&pageSize=20'
```

Фильтры `periodId`, `facilityId` и `scope` можно комбинировать. Если указан `page` или `pageSize`, используются значения по умолчанию 1 и 20 соответственно. Максимальный размер страницы — 100. Без обоих параметров возвращаются все подходящие записи. `X-Total-Count` содержит число записей по переданным фильтрам до пагинации.

Невалидный запрос (400):

```bash
curl -X POST http://localhost:8080/api/facilities -H "Content-Type: application/json" -d '{"name":"","city":""}'
```
```json
{"title":"One or more validation errors occurred.","status":400,
 "errors":{"City":["Город обязателен"],"Name":["Название обязательно"]}}
```

Несуществующий ресурс (404):

```bash
curl http://localhost:8080/api/facilities/999
```
```json
{"title":"Ресурс не найден","status":404,"detail":"Объект учёта 999 не найден"}
```

> В Windows кириллицу в теле запроса удобнее отправлять через Swagger или из файла (`--data-binary @body.json`).

## Требования

- Docker Desktop (для запуска через Docker)
- .NET SDK 10.0 и PostgreSQL 16+ (для запуска без Docker)

## Запуск через Docker

```bash
cp .env.example .env
```

В PowerShell используйте `Copy-Item .env.example .env`. Откройте `.env` и замените `REPLACE_WITH_LOCAL_PASSWORD` в `POSTGRES_PASSWORD` своим локальным паролем PostgreSQL. Затем запустите Docker Compose.

```bash
docker compose up --build
```

При старте API сам применяет миграции и заполняет пустую БД демо-данными. Откройте `http://localhost:8080/swagger`.

Остановить: `docker compose down`. Остановить и удалить данные: `docker compose down -v`.

## Запуск без Docker

1. Установите PostgreSQL.
2. Задайте строку подключения (пароль в репозиторий не попадает):

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=carbon_inventory;Username=postgres;Password=<пароль>" --project CarbonInventory.Api
   ```

3. Запустите:

   ```bash
   dotnet run --project CarbonInventory.Api
   ```

   Сервис откроется на `http://localhost:5080/swagger`. База данных и таблицы создадутся автоматически.

## Миграции

Схема БД создаётся миграциями EF Core из папки `CarbonInventory.Api/Data/Migrations`. Они применяются автоматически при старте приложения.

Новая миграция после изменения сущностей:

```bash
dotnet tool restore
dotnet ef migrations add <Имя> --project CarbonInventory.Api --output-dir Data/Migrations
```

## Тесты

```bash
dotnet test
```

Модульные тесты без БД (репозитории подменены через NSubstitute). Они проверяют:
- формулу расчёта;
- создание записи с сохранением коэффициента;
- 404 для несуществующих ссылок;
- запрет изменений в утверждённом периоде;
- утверждение периода;
- отчёт (итоги, доли по Scope и объектам);
- уникальность и запрет удаления используемых данных;
- валидацию запросов.

## Конфигурация и секреты

| Параметр | Где задаётся |
|---|---|
| `ConnectionStrings__Default` | user-secrets или переменная окружения; в Docker собирается из `.env` |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `API_PORT` | файл `.env` (шаблон — `.env.example`) |

Рабочий пароль хранится в локальном `.env`, который исключён через `.gitignore`. В `.env.example` оставлена заглушка, а в `appsettings.json` отсутствует строка подключения.

## Демо-данные

- **Объекты:** 1 — Завод «Северный», 2 — Головной офис, 3 — Автопарк.
- **Коэффициенты:** 1 — дизель, 2 — природный газ, 3 — электроэнергия, 4 — теплоэнергия, 5 — авиаперелёты.
- **Периоды:** 1 — 2026-Q3 (утверждён), 2 — 2026-Q4 (черновик).
- **Записи:** 9 записей о деятельности.

У демо-коэффициентов в `source` указано «Демонстрационные данные». Для пользовательских коэффициентов можно указать публикацию или ссылку. Если источник старого коэффициента неизвестен, `source` остаётся `null`.

## Структура проекта

```
CarbonInventory/
├── CarbonInventory.Api/
│   ├── Controllers/     4 контроллера
│   ├── Services/        бизнес-логика и калькулятор выбросов
│   ├── Repositories/    доступ к БД
│   ├── Data/            AppDbContext, миграции, демо-данные
│   ├── Entities/        таблицы БД
│   ├── Dtos/            запросы и ответы
│   ├── Exceptions/      исключения и обработчик ошибок
│   ├── Program.cs       регистрация сервисов и запуск
│   └── Dockerfile
├── CarbonInventory.Tests/   модульные тесты
├── docker-compose.yml
└── .env.example
```

## Сценарий демонстрации

1. Открыть Swagger. `GET /api/facilities` — список объектов.
2. `POST /api/facilities` → 201, показать `Location`. `PUT` → 200. `DELETE` → 204. Повторный `GET` по этому id → 404.
3. `POST /api/activities` в период 2 (черновик) → выбросы посчитаны автоматически.
4. `GET /api/reporting-periods/2/report` — итог и доли по Scope и объектам. Скачать CSV через `/api/reporting-periods/2/report.csv`.
5. `POST /api/reporting-periods/2/approve` → период утверждён. Попытка `DELETE` записи этого периода → 409.
6. `POST /api/facilities` с пустым названием → 400 с сообщениями об ошибках.
7. `GET /api/facilities/999` → 404.

## Участники и роли

| Участник | Роль |
|---|---|
| Шынғыс Дархан Нұрланұлы | Справочники (объекты, коэффициенты), записи о деятельности, БД и миграции, демо-данные, Docker, README |
| Захаров Илья Александрович | Расчёт выбросов, отчёт и утверждение периодов, модульные тесты, Swagger, обработка ошибок |

## Ограничения и развитие

- Нет авторизации. План: JWT с ролями «аналитик» и «утверждающий».
- Нет импорта данных из Excel/CSV.
- Коэффициенты демонстрационные.
- Отчёт считается в памяти. Для больших объёмов агрегацию стоит перенести в SQL.
- Пагинация реализована для записей о деятельности.
