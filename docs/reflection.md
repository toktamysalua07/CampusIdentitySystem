# Теория, бақылау сұрақтары және рефлексия

**Студент:** Alua · **Жоба:** CampusIdentitySystem · **Тақырып:** ASP.NET Core Identity жүйесі арқылы тіркелу, кіру және рөлдік рұқсаттарды іске асыру

---

## 1. Негізгі ұғымдар (жобадағы мысалдармен)

### Аутентификация (Authentication)
Пайдаланушының **кім екенін растау**. Жобада `AccountController.Login` әрекеті email мен құпия сөзді
`SignInManager.PasswordSignInAsync` арқылы тексереді; сәтті болса, `CampusIdentity.Auth` атты HttpOnly cookie беріледі.
Келесі сұраныстарда `app.UseAuthentication()` осы cookie-ден `User` объектісін қалпына келтіреді.

### Авторизация (Authorization)
Расталған пайдаланушының **не істей алатынын тексеру**. Мысалы, `StudentsController` `[Authorize]` арқылы тек кірген
пайдаланушыларға ашық, ал `Delete` әрекеті `[Authorize(Roles = "Admin")]` арқылы тек әкімшіге рұқсат етілген.
Student бұл әрекетке POST жіберсе, `app.UseAuthorization()` оны `/Account/AccessDenied` бетіне бұрады.

### IdentityUser
Identity-дің дайын пайдаланушы класы: `Id`, `UserName`, `Email`, `PasswordHash`, `SecurityStamp`, `LockoutEnd`,
`AccessFailedCount` т.б. Біздің `Models/ApplicationUser.cs` одан мұраланып, `FirstName`, `LastName`, `CreatedAt` өрістерін қосады.

### IdentityDbContext
EF Core контексі, Identity кестелерін (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
`AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`) сипаттайды. Жобада:
`public class AppDbContext : IdentityDbContext<ApplicationUser>` (`Data/AppDbContext.cs`).

### UserManager\<TUser\>
Пайдаланушыларды басқаратын негізгі қызмет. Жобада: `CreateAsync(user, password)` — тіркелу,
`AddToRoleAsync(user, "Student")` — рөл беру, `IsInRoleAsync` — Admin-ді жоюдан қорғау, `DeleteAsync` — студентті жою,
`UpdateAsync` — профильді өңдеу.

### SignInManager\<TUser\>
Кіру және шығу операциялары. `PasswordSignInAsync(..., lockoutOnFailure: true)` — кіру және 5 қатеден кейін бұғаттау,
`SignInAsync` — тіркелгеннен кейін бірден кіргізу, `SignOutAsync` — шығу, `RefreshSignInAsync` — профиль өзгергенде cookie-ді жаңарту.

### RoleManager\<TRole\>
Рөлдерді басқарады. `IdentitySeeder` ішінде `RoleExistsAsync("Admin")` тексеріліп, жоқ болса ғана `CreateAsync(new IdentityRole("Admin"))` шақырылады.

### [Authorize]
Әрекетке/контроллерге тек кірген пайдаланушыны жібереді. Қонақ `/Dashboard`-қа кірсе — 302 арқылы
`/Account/Login?ReturnUrl=%2FDashboard` бетіне бағытталады (тест `S01`). `Roles = "Admin"` параметрі рөлді де тексереді.

### [ValidateAntiForgeryToken]
CSRF (сайтаралық жалған сұраныс) шабуылынан қорғайды. Razor `<form method="post">` жасырын `__RequestVerificationToken`
өрісін қосады, сервер оны cookie-мен салыстырады. Токенсіз `POST /Account/Logout` → **400 Bad Request** (тест `S14`).

### Password Hashing
Identity құпия сөзді `PasswordHasher` (PBKDF2, тұз қосылған) арқылы хэштейді. Дерекқорда ашық құпия сөз жоқ:
`PasswordHash` мәні `AQAAAAIAAYag…` (V3 форматы, 84 таңба) түрінде сақталады. Тест `S02` хэштің құпия сөзді қамтымайтынын тексереді.

### ModelState
Модель байланыстыру мен DataAnnotations тексерісінің нәтижесі. `Register` POST әрекетінде
`if (!ModelState.IsValid) return View(model);` — қателер формаға қайтарылады. Identity қателері де
`ModelState.AddModelError("Password", error.Description)` арқылы осында қосылады.

### Role Seeding
Іске қосылғанда қажетті рөлдерді алдын ала жасау. `IdentitySeeder.SeedAsync` `Admin` және `Student` рөлдерін тек жоқ болса жасайды,
Admin аккаунтын тек User Secrets-те `SeedAdmin:*` берілсе жасайды және бар Student-ті ешқашан Admin-ге көтермейді.

### Migrations
Модель өзгерістерін дерекқор схемасына көшіру. `dotnet ef migrations add InitialCreate` → `Migrations/20261129174926_InitialCreate.cs`,
`dotnet ef database update` → кестелер мен `__EFMigrationsHistory` жасалады (жазба: `20261129174926_InitialCreate`, `10.0.15`).

---

## 2. Бақылау сұрақтары

**1. Аутентификация мен авторизацияның айырмашылығы қандай?**
**Дұрыс жауап: Ә) Аутентификация пайдаланушыны растайды, авторизация оның құқықтарын тексереді.**
Түсіндірме: алдымен `PasswordSignInAsync` «бұл — Айгерім» екенін растайды, содан кейін `[Authorize(Roles = "Admin")]` оның студентті жоя алатын-алмайтынын тексереді.

**2. Identity жүйесінде пайдаланушыларды басқаратын негізгі қызмет қайсысы?**
**Дұрыс жауап: А) UserManager\<TUser\>.**
Түсіндірме: жасау, іздеу, жаңарту, жою, рөл беру — барлығы `UserManager<ApplicationUser>` әдістері.

**3. Тек жүйеге кірген пайдаланушыларға қолжетімділікті шектейтін атрибут қайсысы?**
**Дұрыс жауап: Ә) [Authorize].**
Түсіндірме: `DashboardController`, `StudentsController`, `ProfileController` осы атрибутпен белгіленген; қонақ Login бетіне бағытталады.

**4. Жүйеге кіру және шығу операцияларын қай қызмет орындайды?**
**Дұрыс жауап: А) SignInManager\<TUser\>.**
Түсіндірме: `PasswordSignInAsync` және `SignOutAsync` — `SignInManager` әдістері.

**5. IdentityDbContext\<TUser\> типінің namespace атауы қайсысы?**
**Дұрыс жауап: А) Microsoft.AspNetCore.Identity.EntityFrameworkCore.**
Түсіндірме: `AppDbContext.cs` файлында `using Microsoft.AspNetCore.Identity.EntityFrameworkCore;` жазылған; ол аттас NuGet пакетінен келеді.

**6. Жаңа пайдаланушыға Student рөлін тағайындаудың дұрыс тәсілі қайсысы?**
**Дұрыс жауап: Ә) await userManager.AddToRoleAsync(user, "Student").**
Түсіндірме: `AccountController.Register` ішінде дәл осылай (`RoleNames.Student` тұрақтысымен) шақырылады және нәтижесі (`IdentityResult`) тексеріледі.

**7. Тек Admin рөліне рұқсат беретін жазылым қайсысы?**
**Дұрыс жауап: Ә) [Authorize(Roles = "Admin")].**
Түсіндірме: `AdminController` және `StudentsController.Delete` осы атрибутпен қорғалған.

**8. POST арқылы орындалатын Logout әрекетін CSRF шабуылынан қорғау үшін не қолданылады?**
**Дұрыс жауап: А) [ValidateAntiForgeryToken].**
Түсіндірме: `Logout` әрекетінде `[HttpPost] [Authorize] [ValidateAntiForgeryToken]`; токенсіз сұраныс 400 қайтарады.

**9. Identity кестелерін жасағаннан кейін дерекқор схемасын жаңартатын команда қайсысы?**
**Дұрыс жауап: А) dotnet ef database update.**
Түсіндірме: бұл команда әлі қолданылмаған миграцияларды (`InitialCreate`) SQLite дерекқорына қолданады.

**10. Student рөліндегі пайдаланушы Delete әрекетіне кіргенде күтілетін дұрыс нәтиже қандай?**
**Дұрыс жауап: Ә) Қолжетімділікке тыйым салынады.**
Түсіндірме: тест `S11` — Student жарамды antiforgery токенімен `POST /Students/Delete/{id}` жіберді → `302 → /Account/AccessDenied`, мақсатты аккаунт дерекқорда қалды.

---

## 3. Рефлексия сұрақтары

### 3.1. Неліктен пайдаланушы рөлін формадағы жасырын өрістен тікелей қабылдауға болмайды?
Жасырын өріс (`<input type="hidden">`) тек браузерде жасырын — пайдаланушы оны DevTools немесе кез келген HTTP клиент арқылы
оңай өзгерте алады. Егер сервер `Role` мәнін формадан қабылдаса, кез келген адам `Role=Admin` жіберіп, өзін әкімші ете алар еді
(overposting / mass assignment). Сондықтан жобада `RegisterViewModel`-де `Role` өрісі мүлдем жоқ, ал рөл тек серверде
`AddToRoleAsync(user, RoleNames.Student)` арқылы беріледі. Мұны тест `S06` тексерді: формаға `Role=Admin`, `Roles=Admin`,
`IsAdmin=true` қосылды, бірақ дерекқордағы рөлдер `[Student]` болды және `/Admin` беті `AccessDenied`-ке бағыттады.

### 3.2. Student рөлінің Delete батырмасын интерфейсте жасыру серверлік авторизацияны алмастыра ала ма? Неліктен?
Жоқ. Батырманы жасыру — тек UX: ол пайдаланушыны шатастырмау үшін. Шабуылдаушы батырманы басудың қажеті жоқ — ол
`POST /Students/Delete/{id}` сұранысын тікелей жібере алады. Тіпті жарамды antiforgery токенін де ала алады, өйткені ол
өз сессиясындағы кез келген формада (мысалы, Logout формасында) бар. Сондықтан нақты қорғаныс серверде:
`[Authorize(Roles = "Admin")]` және мақсатты аккаунттың рөлін `IsInRoleAsync` арқылы қайта тексеру. Тест `S11` дәл осы жағдайды
тексерді: Student жарамды токенмен POST жіберді → `302 /Account/AccessDenied`, ал `FindByIdAsync` мақсатты пайдаланушыны тапты
(жойылмады). Батырманың жоқтығы бөлек тексерілді (`S10`, браузерде батырмалар саны 0).

### 3.3. Тіркелу кезінде қате шықса, оны журналдан және ModelState арқылы қалай тексердіңіз?
`AccountController.Register` екі деңгейде журнал жазады (құпия сөзсіз, тек өріс атаулары мен қате кодтары):

1. **ModelState деңгейі** — DataAnnotations қатесі болса, жарамсыз өрістер журналға жазылып, форма қайтарылады.
   Тест кезіндегі нақты жазбалар:
   ```text
   Registration rejected by ModelState. Invalid fields: Email, LastName, Password, FirstName, ConfirmPassword   ← бос форма (S03)
   Registration rejected by ModelState. Invalid fields: Email                                                ← "not-an-email"
   Registration rejected by ModelState. Invalid fields: FirstName                                            ← "А" (2 таңбадан қысқа)
   Registration rejected by ModelState. Invalid fields: ConfirmPassword                                      ← құпия сөздер сәйкес емес
   ```
2. **IdentityResult деңгейі** — `CreateAsync` сәтсіз болса, `result.Errors` кодтары журналға жазылады, ал сипаттамалары
   `ModelState.AddModelError` арқылы тиісті өріс астында шығады:
   ```text
   Registration rejected by Identity: DuplicateUserName, DuplicateEmail                ← S04, қайталанған email
   Registration rejected by Identity: PasswordRequiresNonAlphanumeric, PasswordRequiresUpper   ← браузерде "qwerty12"
   ```
   Соңғысы [03-register-validation.png](screenshots/03-register-validation.png) скриншотында көрінеді: құпия сөз өрісінің астында
   екі қазақша Identity хабарламасы шықты. Ал HTML деңгейінде тесттер `field-validation-error` класының бар екенін және
   дерекқордағы пайдаланушылар саны өзгермегенін тексерді.

---

## 4. Қорытынды: нақты кездескен мәселе және оның шешімі

**Мәселе.** Скриншоттарды қарап шыққанда тіркелу формасына `qwerty12` құпия сөзі енгізілгенде журналда **екі** Identity қатесі
(`PasswordRequiresNonAlphanumeric, PasswordRequiresUpper`) тұрғанын, ал бетте тек **біреуі** көрсетілгенін байқадым.
Себебі: `<span asp-validation-for="Password">` тег-хелпері өріс үшін тек бірінші қатені шығарады. Пайдаланушы бірінші қатені түзетіп,
қайта жіберген соң ғана екіншісін көрер еді — бұл ыңғайсыз.

**Шешім.** `Register.cshtml`-де `ModelState["Password"].Errors` тізімінің қалған элементтері (бірінші қатеден кейінгілер) де шығарылатын болды.
Қайта тексеру: скриншот қайта түсірілді — енді екі хабарлама да көрінеді; барлық интеграциялық тесттер қайта іске қосылып өтті (соңғы нәтиже: 44/44).

Бұл жобадан алған басты сабағым: **қауіпсіздік серверде жасалады** — рөл формадан алынбайды, батырманы жасыру авторизацияны алмастырмайды,
ал әр шешімді тек интерфейспен емес, тікелей HTTP сұраныстары мен дерекқор күйін тексеретін тесттермен растау керек.
