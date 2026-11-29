# CampusIdentitySystem

**Студент:** Alua
**Тапсырма (5-апта):** ASP.NET Core Identity жүйесі арқылы тіркелу, кіру және рөлдік рұқсаттарды іске асыру
**Интерфейстегі атрибуция:** Alua — Week 5 Coursework

## Жоба сипаттамасы

CampusIdentitySystem — студенттер мен әкімшілерге арналған университет порталы (ASP.NET Core MVC).
Пайдаланушы тіркеледі, жүйеге кіреді және рөліне қарай (Admin немесе Student) әртүрлі беттер мен
әрекеттерге қол жеткізеді. Барлық рұқсаттар интерфейсте ғана емес, серверде `[Authorize]` арқылы тексеріледі.

## Мүмкіндіктер

- Тіркелу: DataAnnotations валидациясы, күшті құпия сөз талаптары, Student рөлін тек серверде тағайындау.
  `CreateAsync` + `AddToRoleAsync` бір EF Core транзакциясында: рөл берілмесе немесе ерекше жағдай болса — rollback,
  рөлсіз аккаунт қалмайды және пайдаланушы жүйеге кіргізілмейді.
- Кіру / шығу: `SignInManager`, «Мені есте сақтау», 5 сәтсіз әрекеттен кейін бұғаттау, Logout тек POST арқылы.
- Рөлдер: `Admin` және `Student`, іске қосылғанда `RoleManager` арқылы идемпотентті seed.
- Студенттер тізімі: аватар (инициалдар), іздеу, сұрыптау, беттеу. Admin email және «Жою» батырмасын көреді.
- Студентті жою: тек Admin, растау терезесі арқылы, мақсатты аккаунттың рөлі серверде тексеріледі.
- Басқару тақтасы (жеке), әкімші тақтасы (дерекқордан нақты статистика), профиль (аты-жөнді өңдеу).
- 403 (Access Denied), 404 және 500 беттері.
- Үш тіл: **қазақша (әдепкі)**, орысша, ағылшынша. Тіл cookie-де сақталады.
- Light / Dark / System тақырыптары (`localStorage`, бет жүктелгенде жыпылықтамайды).
- Мобильді құрылғыларға бейімделген, пернетақтамен басқаруға болатын интерфейс.

## Технологиялар (нақты нұсқалар)

| Компонент | Нұсқа |
|---|---|
| .NET SDK | 10.0.401 (`net10.0`) |
| ASP.NET Core MVC + Razor Views | 10.0 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.15 |
| Microsoft.EntityFrameworkCore.Sqlite / Design | 10.0.15 |
| dotnet-ef (жергілікті tool manifest) | 10.0.15 |
| SQLite (SQLitePCLRaw.bundle_e_sqlite3) | 2.1.13 |
| xUnit / Microsoft.AspNetCore.Mvc.Testing | 2.9.3 / 10.0.15 |
| Frontend | Razor, өз CSS-і (Bootstrap жоқ), vanilla JS, jQuery Validation |

## Жоба құрылымы

```text
CampusIdentitySystem/                     ← репозиторий түбірі
├── .config/dotnet-tools.json             ← dotnet-ef 10.0.15
├── .editorconfig, .gitignore
├── CampusIdentitySystem.sln
├── README.md
├── CampusIdentitySystem/                 ← веб-қосымша
│   ├── Controllers/   Home, Account, Dashboard, Students, Profile, Admin
│   ├── Data/          AppDbContext.cs, IdentitySeeder.cs
│   ├── Models/        ApplicationUser.cs, ErrorViewModel.cs
│   ├── ViewModels/    Register, Login, Student, Dashboard, Profile
│   ├── Constants/     RoleNames.cs
│   ├── Localization/  SharedResource, CultureSettings, LocalizedIdentityErrorDescriber
│   ├── Resources/Localization/  SharedResource(.kk-KZ/.ru-RU/.en-US).resx
│   ├── Services/      AppClaimsPrincipalFactory, ToastExtensions
│   ├── TagHelpers/    IconTagHelper (SVG белгішелер)
│   ├── Migrations/    20261129174926_InitialCreate
│   ├── Views/         Razor беттері
│   ├── wwwroot/       css/site.css, js/site.js, js/theme-init.js, icons/sprite.svg
│   └── Program.cs
├── CampusIdentitySystem.Tests/           ← xUnit интеграциялық тесттері (44 тест)
└── docs/
    ├── screenshots/   10 нақты скриншот
    ├── testing.md
    └── reflection.md
```

## Identity конфигурациясы

`Program.cs` ішінде:

- `AddIdentity<ApplicationUser, IdentityRole>()` + `AddEntityFrameworkStores<AppDbContext>()`
- Құпия сөз: кемінде **8** таңба, бас әріп, кіші әріп, цифр және арнайы таңба міндетті.
- `RequireUniqueEmail = true` (UserName = Email).
- Lockout: **5** сәтсіз әрекеттен кейін 15 минутқа бұғаттау (`lockoutOnFailure: true`).
- Cookie: `HttpOnly`, `SecurePolicy = Always`, `SameSite = Lax`, `LoginPath = /Account/Login`,
  `AccessDeniedPath = /Account/AccessDenied`.
- Құпия сөздер Identity-дің кірістірілген `PasswordHasher` (PBKDF2) арқылы хэштеледі — ашық мәтін сақталмайды.
- `LocalizedIdentityErrorDescriber` — Identity қателері үш тілде.

## Рөлдер мен рұқсаттар матрицасы

| Ресурс | Guest | Student | Admin |
|---|---|---|---|
| Home | Иә | Иә | Иә |
| Register | Иә | Жоқ | Жоқ |
| Login | Иә | Жоқ | Жоқ |
| Dashboard | Жоқ | Иә | Иә |
| Students Directory | Жоқ | Иә | Иә |
| Profile | Жоқ | Иә | Иә |
| Delete Student | Жоқ | Жоқ | Иә |
| Admin Dashboard | Жоқ | Жоқ | Иә |
| Logout | Жоқ | Иә | Иә |

Іске асыру: `StudentsController` — `[Authorize]`; `Delete` — `[HttpPost] [Authorize(Roles = "Admin")] [ValidateAntiForgeryToken]`;
`AdminController` — `[Authorize(Roles = "Admin")]`. Кірген пайдаланушы Register/Login бетін ашса, Dashboard-қа бағытталады.
Admin өзін немесе басқа Admin-ді студентті жою әрекеті арқылы жоя алмайды.

## Орнату алғышарттары

- .NET SDK 10.0.x (`dotnet --version`)
- HTTPS әзірлеу сертификаты: `dotnet dev-certs https --trust`
- Git (міндетті емес)

## Іске қосу командалары

Барлық командалар **репозиторий түбірінен** (`CampusIdentitySystem.sln` жатқан қалта) орындалады,
`--project` параметрі веб-жобаны көрсетеді:

```bash
# 1. NuGet пакеттерін қалпына келтіру
dotnet restore

# 2. Жергілікті dotnet-ef құралын қалпына келтіру (.config/dotnet-tools.json)
dotnet tool restore

# 3. Құрастыру
dotnet build

# 4. Миграцияны қолдану (CampusIdentitySystem/CampusIdentitySystem.db файлы жасалады)
dotnet ef database update --project CampusIdentitySystem

# 5. Іске қосу → https://localhost:7247
dotnet run --project CampusIdentitySystem --launch-profile https

# 6. Тесттер
dotnet test
```

Егер команданы веб-жоба қалтасынан (`CampusIdentitySystem/CampusIdentitySystem/`) орындасаңыз,
`--project` параметрін алып тастауға болады: `dotnet ef database update`, `dotnet run`.

> Қосымша іске қосылғанда да `Database.MigrateAsync()` шақырылады (`Database:ApplyMigrationsOnStartup = true`).
> Бұл `EnsureCreated` емес — тек репозиторийдегі миграциялар қолданылады.

Жаңа миграция қосу (тек модель өзгерсе): `dotnet ef migrations add <Атауы> --project CampusIdentitySystem`

## Admin аккаунтын баптау (User Secrets)

Admin деректері кодта да, `appsettings.json`-да да жоқ. Оларды **веб-жоба қалтасынан** User Secrets арқылы беріңіз:

```bash
cd CampusIdentitySystem
dotnet user-secrets set "SeedAdmin:Email" "admin@campus.example"
dotnet user-secrets set "SeedAdmin:Password" "<КҮШТІ_ҚҰПИЯ_СӨЗ>"
dotnet user-secrets set "SeedAdmin:FirstName" "<АТЫ>"
dotnet user-secrets set "SeedAdmin:LastName" "<ТЕГІ>"
```

Немесе орта айнымалылары арқылы (PowerShell): `$env:SeedAdmin__Email = "..."`, `$env:SeedAdmin__Password = "..."`.

- Конфигурация жоқ болса — рөлдер жасалады, бірақ қауіпсіз емес әдепкі Admin **жасалмайды** (журналда ескерту).
- Көрсетілген email-мен Student аккаунты бұрыннан бар болса — ол Admin-ге **көтерілмейді** (журналда ескерту).
- Құпия сөз Identity талаптарына сай болуы керек, әйтпесе қате коды журналға жазылады.

## Тестілеу

```bash
dotnet test        # репозиторий түбірінен
```

44 xUnit интеграциялық тест (`WebApplicationFactory<Program>`, әр тест класына жеке уақытша SQLite дерекқоры),
оның ішінде тіркелу атомарлығының 4 тесті (`RegistrationAtomicityTests`). Соңғы нәтиже: **44 / 44 өтті**. Толығырақ: [docs/testing.md](docs/testing.md).

## Скриншоттар

| # | Бет | Файл |
|---|---|---|
| 1 | Басты бет | [01-home.png](docs/screenshots/01-home.png) |
| 2 | Тіркелу | [02-register.png](docs/screenshots/02-register.png) |
| 3 | Тіркелу валидациясы (Identity қателері) | [03-register-validation.png](docs/screenshots/03-register-validation.png) |
| 4 | Кіру | [04-login.png](docs/screenshots/04-login.png) |
| 5 | Қонақты Login-ге бағыттау | [05-guest-redirect.png](docs/screenshots/05-guest-redirect.png) |
| 6 | Student: тізім, Delete жоқ | [06-student-directory.png](docs/screenshots/06-student-directory.png) |
| 7 | Student: /Admin → 403 | [07-student-access-denied.png](docs/screenshots/07-student-access-denied.png) |
| 8 | Admin: тізім, Delete бар | [08-admin-directory.png](docs/screenshots/08-admin-directory.png) |
| 9 | Admin: сәтті жою | [09-admin-delete-success.png](docs/screenshots/09-admin-delete-success.png) |
| 10 | Қараңғы тақырып | [10-dark-mode.png](docs/screenshots/10-dark-mode.png) |

![Басты бет](docs/screenshots/01-home.png)

## Қауіпсіздік

- Identity құпия сөз хэштеуі (PBKDF2), ашық құпия сөз сақталмайды және журналға жазылмайды.
- Барлық `IdentityResult` мәндері (`CreateAsync`, `AddToRoleAsync`, `DeleteAsync`, `UpdateAsync`, `RoleManager.CreateAsync`)
  айнымалыға сақталып, `Succeeded` тексеріледі; қате кодтары журналға жазылады, пайдаланушыға локализацияланған хабарлама шығады.
  Тіркелуде rollback-тің өзі сәтсіз болса, бұл `Critical` деңгейде журналға жазылады және «тоқтатылды» деп жалған мәлімдеме жасалмайды.
- Рөлдік авторизация серверде (`[Authorize]`, `[Authorize(Roles = "Admin")]`), батырманы жасыру — тек UX.
- CSRF: барлық POST әрекеттерінде `[ValidateAntiForgeryToken]` (Logout, Delete, Register, Login, Profile, SetLanguage).
- Overposting: формалар тек ViewModel қабылдайды, `ApplicationUser` формадан байланыстырылмайды, Role өрісі жоқ.
- Open redirect: `Url.IsLocalUrl` + `LocalRedirect`.
- Бір жалпы кіру қатесі (email бар-жоғы ашылмайды), lockout.
- HttpOnly + Secure + SameSite cookie, HTTPS redirection, Production-да HSTS және қауіпсіз қате беті.
- Қауіпсіздік тақырыптары: CSP, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`.
- Razor HTML encoding, EF Core параметрленген сұраулары, құпиялар User Secrets/орта айнымалыларында.
- Журналға тек пайдаланушы ID және Identity қате кодтары жазылады.

## Қорытынды

Жоба 5-апта тапсырмасының барлық міндетті талаптарын орындайды: Identity және SQLite конфигурациясы,
InitialCreate миграциясы, рөлдерді seed жасау, тіркелу/кіру/шығу, Student және Admin рұқсаттары,
серверлік қорғаныс, үш тілді интерфейс және тақырыптар. Әр талап интеграциялық тестпен және нақты
скриншотпен расталған. Теориялық сұрақтар мен рефлексия: [docs/reflection.md](docs/reflection.md).
