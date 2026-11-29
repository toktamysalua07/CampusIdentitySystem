# Тестілеу есебі — CampusIdentitySystem

**Студент:** Alua · **Күні:** 2026-11-29 · **Орта:** Windows 11, .NET SDK 10.0.401

## Әдіс

1. **Автоматты интеграциялық тесттер** — xUnit + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`).
   Әр тест класы `%TEMP%`-те **жеке уақытша SQLite дерекқорын** алады; миграциялар іске қосылғанда қолданылады, тест аяқталған соң файл өшіріледі.
   Сұраныстар нақты HTTP конвейерінен өтеді (cookie, antiforgery, авторизация). Antiforgery токендері беттегі нақты формадан алынады.
2. **Браузерлік smoke-тест** — Playwright (Chromium, headless) іске қосылған қосымшада (`https://localhost:7247`):
   демо студенттерді UI арқылы тіркеу, 10 скриншот, тіл және тақырып ауыстыру, 390 px мобильді көрініс.

Команда (репозиторий түбірінен): `dotnet test`

**Нәтиже:** `Total tests: 40 · Passed: 40 · Failed: 0` (соңғы іске қосу, 0 build warning).

## Міндетті сценарийлер

| # | Сценарий | Рөл | Күтілетін нәтиже | Нақты нәтиже | Күйі | Дәлел |
|---|---|---|---|---|---|---|
| 1 | Қорғалған беттерге кіру | Guest | `/Dashboard`, `/Students`, `/Profile`, `/Admin` → 302 Login | 302 → `/Account/Login?ReturnUrl=...` (4 URL) | Passed | `S01_Guest_IsRedirectedToLogin_FromProtectedPages`, [05](screenshots/05-guest-redirect.png) |
| 2 | Дұрыс тіркелу | Guest | Аккаунт жасалады, рөлі Student, кіріп Dashboard-қа өтеді | 302 → `/Dashboard`; БД-да рөлдер = `[Student]`; PasswordHash бос емес, құпия сөзді қамтымайды | Passed | `S02_ValidRegistration_...`; браузерде 9 демо студент UI арқылы тіркелді |
| 3 | Бос / жарамсыз тіркелу | Guest | Форма қателермен қайтарылады, аккаунт жасалмайды | 200, `field-validation-error`; пайдаланушылар саны өзгермеді (3 жағдай) | Passed | `S03_EmptyOrInvalidRegistration_IsRejected` |
| 4 | Қайталанған email | Guest | Қабылданбайды | 200, «…бұрыннан тіркелген» (қазақша `DuplicateEmail`); осы email-мен 1 ғана аккаунт | Passed | `S04_DuplicateEmail_IsRejected` |
| 5 | Әлсіз / сәйкес емес құпия сөз | Guest | Қабылданбайды | 5 жағдайдың бәрінде 200 + қате, аккаунт жасалмады | Passed | `S05_WeakOrMismatchedPassword_IsRejected`, [03](screenshots/03-register-validation.png) |
| 6 | Жалған `Role=Admin` параметрі | Guest | Admin құқығы берілмейді | Рөлдер = `[Student]`; `/Admin` → 302 AccessDenied | Passed | `S06_ForgedRoleAdminParameter_DoesNotGrantAdmin` |
| 7 | Дұрыс кіру | Student | Кіру сәтті | 302 → `/Dashboard`; `CampusIdentity.Auth` cookie: `httponly`, `secure`; сыртқы ReturnUrl → `/Dashboard` | Passed | `S07_ValidLogin_Succeeds`, `S07_Login_WithExternalReturnUrl_...`, [04](screenshots/04-login.png) |
| 8 | Қате кіру | Guest | Кіру жоқ, жалпы хабарлама | Қате құпия сөз және жоқ email — бірдей хабарлама, auth cookie жоқ; 5 қатеден кейін `IsLockedOut = true` | Passed | `S08_InvalidLogin_...`, `S08_FiveFailedLogins_LockTheAccount` |
| 9 | Студенттер тізімі | Student | 200, тізім көрінеді | 200; студент аты бар, басқалардың email-і жоқ | Passed | `S09_Student_CanAccessStudentsDirectory`, [06](screenshots/06-student-directory.png) |
| 10 | Delete батырмасы | Student | Көрінбейді | HTML-де `/Students/Delete` жоқ; браузерде батырмалар саны: **0** | Passed | `S10_Student_DoesNotSeeDeleteControls`, [06](screenshots/06-student-directory.png) |
| 11 | Тікелей POST Delete (жарамды токенмен) | Student | Тыйым салынады, мақсат БД-да қалады | 302 → `/Account/AccessDenied`; мақсатты пайдаланушы **БД-да бар**; `/Admin` → 403 беті | Passed | `S11_Student_CannotDeleteViaDirectPost_...`, `S11_Student_CannotOpenAdminDashboard`, [07](screenshots/07-student-access-denied.png) |
| 12 | Студентті көру және жою | Admin | Delete бар, жою сәтті | Тізімде email және Delete формасы; POST → 302 `/Students`; мақсат **БД-дан жойылды**. Браузерде батырмалар саны: **6**, toast: «Тимур Ахметов студенті сәтті жойылды.» | Passed | `S12_Admin_CanViewAndDeleteStudent`, [08](screenshots/08-admin-directory.png), [09](screenshots/09-admin-delete-success.png) |
| 13 | Басқа Admin-ді жою | Admin | Қабылданбайды | 302 + қате toast; екінші Admin **БД-да қалды**; өзін жою да қабылданбады | Passed | `S13_Admin_CannotDeleteAnotherAdmin`, `S13_Admin_CannotDeleteSelf` |
| 14 | Antiforgery токенсіз POST | Admin / Student / Guest | 400 | Delete → 400 (мақсат қалды); Logout → 400 (сессия сақталды); Register, Login → 400 | Passed | `S14_*` (4 тест) |
| 15 | Logout тек POST | Student | GET шығармайды, POST шығарады | GET `/Account/Logout` → 404 (GET үшін әрекет жоқ), `/Dashboard` әлі 200; POST + токен → 302 `/`, кейін `/Dashboard` → Login | Passed | `S15_Logout_ViaGet_...`, `S15_Logout_ViaPost_WithToken_SignsOut` |
| 16 | Рөлдерді seed жасаудың идемпотенттілігі | — | Қайталау көшірме жасамайды | Seed 3 рет → рөлдер дәл `[Admin, Student]`, seed Admin 1; бар Student Admin-ге көтерілмеді; конфигурация жоқта 2 рөл, 0 пайдаланушы | Passed | `S16_*` (3 тест); қосымшаны 2-рет іске қосқанда журнал: `Seed Admin account already exists`, жаңа рөл жасалмады |

## Жою тесттерінің HTTP және дерекқор нәтижелері

| Тест | Сұраныс | HTTP жауап | Дерекқордағы мақсат |
|---|---|---|---|
| Student → Delete (жарамды токен) | `POST /Students/Delete/{id}` | `302 Found → /Account/AccessDenied?ReturnUrl=...` | **Қалды** (`FindByIdAsync` ≠ null) |
| Admin → Delete (Student) | `POST /Students/Delete/{id}` | `302 Found → /Students` | **Жойылды** (`FindByIdAsync` = null) |
| Admin → Delete (басқа Admin) | `POST /Students/Delete/{id}` | `302 Found → /Students` + қате toast | **Қалды** |
| Admin → Delete (өзі) | `POST /Students/Delete/{id}` | `302 Found → /Students` + қате toast | **Қалды** |
| Admin → Delete (токенсіз) | `POST /Students/Delete/{id}` | `400 Bad Request` | **Қалды** |

Тест кезіндегі журнал жазбалары (тек ID, құпия мәндерсіз):

```text
Admin 497f2ccc-… deleted student 77fd7cf5-….
Admin 497f2ccc-… attempted to delete administrator 0d69425e-…. Request rejected.
Admin 497f2ccc-… attempted to delete their own account via the student endpoint.
```

Браузерлік тексеруден кейін `CampusIdentitySystem.db`: рөлдер `Admin`, `Student`; `Admin` = 1, `Student` = 8;
жойылған демо студенттің жолдары = 0; `PasswordHash` форматы — Identity V3 (`AQAAAAIAAYag…`, 84 таңба).

## Қосымша тексерістер

| Тексеріс | Нәтиже | Күйі | Дәлел |
|---|---|---|---|
| 3 тілдегі негізгі беттер (Home, Login, Register, 404, Dashboard, Students, Profile, Admin, AccessDenied) | `<html lang>` дұрыс; аударылмаған ресурс кілті жоқ; Students тақырыбы әр тілде дұрыс | Passed | `LocalizationTests.MainPages_AreFullyLocalized` (kk/ru/en) |
| Әдепкі тіл | Браузер `Accept-Language: en-US` болса да — қазақша | Passed | `DefaultLanguage_IsKazakh` |
| Орысша валидация хабарламалары | «обязательно для заполнения», ағылшынша мәтін жоқ | Passed | `ValidationMessages_AreLocalized_InRussian` |
| Тақырып ауыстыру | Мәзір арқылы Dark → қайта ашқанда `data-theme="dark"` сақталды | Passed | Playwright, [10](screenshots/10-dark-mode.png) |
| Тіл ауыстыру (UI) | РУС / ENG мәзір арқылы: Students беті толық орысша/ағылшынша (тақырып, кесте, батырмалар, беттеу) | Passed | Playwright, көзбен тексерілді |
| Мобильді көрініс (390 px, light/dark) | Көлденең айналдыру жоқ (`scrollWidth ≤ innerWidth`), кесте карточкаларға айналады | Passed | Playwright |
| Light режимде hover | Primary және secondary батырмалардың мәтіні hover кезінде оқылады | Passed | Playwright, көзбен тексерілді |
| Тіркелу бетіндегі JS қателері | Консольде қате жоқ | Passed | Playwright |
| Жоюды растау терезесі | `<dialog>` ашылды, «Иә, жою» → жойылды | Passed | Playwright |

## Тестілеу кезінде табылған және түзетілген мәселелер

| Мәселе | Түзету | Қайта тексеру |
|---|---|---|
| `S15` тестінде GET Logout үшін 405 күтілген, нақты жауап 404 болды (conventional routing GET-ке сай әрекет таппайды). Қауіпсіздік бұзылмаған — сессия сақталды | Тест күтілімі түзетілді: 404 немесе 405, және сессия сақталуы міндетті | 40/40 өтті |
| Admin мәзіріндегі ұзын қазақша/орысша сілтемелер 1366 px-те екі жолға бөлінді | `white-space: nowrap`, контейнер 1220 px, 901–1279 px аралығында нав-белгішелер жасырылады | Скриншоттар қайта түсірілді |
| Мобильді мәзір батырмасы desktop-та көрінді (`.btn` ережесі `display: none`-ды басты) | Селектор `.toolbar .nav-toggle` арқылы күшейтілді | Скриншоттар қайта түсірілді |
| Бірнеше құпия сөз қатесі болса, тек біріншісі көрсетілді | Register бетінде Password өрісінің барлық Identity қателері шығарылады | [03](screenshots/03-register-validation.png) |
| Мобильдегі ұзын email карточкадан шықты | `overflow-wrap: anywhere` | Playwright |

## Тексерілмеген

- Нақты Production ортасында орналастыру (HSTS тақырыбы тек `Testing`/Production режимінде қосылады; код деңгейінде тексерілді, сыртқы домен жоқ).
- Скринридермен (NVDA т.б.) қолмен тестілеу жүргізілген жоқ; ARIA атрибуттары мен пернетақта навигациясы кодта іске асырылған.
