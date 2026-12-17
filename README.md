# ProgressApp

[![Latest release](https://img.shields.io/github/v/release/DiaToR777/ProgressApp)](https://github.com/DiaToR777/ProgressApp/releases/latest)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)
![Platform](https://img.shields.io/badge/platform-Windows-0078D6)

🇬🇧 English · 🇺🇦 [Українська](#українською)

Local-first desktop app for tracking personal goals: set a goal, break it into a time-boxed milestone with daily or weekly actions, check in every day, and track your progress. All data stays on your machine in an encrypted SQLite database (SQLCipher).

| Today | Goal |
| :---: | :---: |
| ![Today](docs/screenshots/today.png) | ![Goal](docs/screenshots/goal.png) |

| Heatmap | History |
| :---: | :---: |
| ![Heatmap](docs/screenshots/heatmap.png) | ![Table](docs/screenshots/table.png) |

## Core Features

- **Goal → milestone → actions:** one active goal at a time, split into a time-boxed milestone with actions at 1–7× per week, editable at any time.
- **Two progress metrics:** days elapsed, and execution stability. Daily actions count the same day; weekly actions (1–6× per week) are tallied at the end of each calendar week, so rest days don't lower the score. Live progress for the current week is shown as `X / Y` on the Today screen.
- **Check-ins:** action checkboxes, a free-text note, a day rating. Saving updates the same day's entry, so you can add or remove checkmarks later in the day.
- **Milestone completion flow:** the app suggests an outcome (achieved at ≥70% execution stability) and you decide — achieved / not achieved / extend by N days.
- **Heatmap & history:** week/month/year heatmap colored by how much of the day's plan was completed, plus a per-day history table.
- **Local & encrypted:** SQLCipher encryption; password login; you can change the password later; automatic `.bak` backup and schema migration when opening an old `v1.x` database.
- **UI & localization:** light/dark themes, English and Ukrainian.

## Architecture & Stack

Clean Architecture — dependencies point inward:

```
WpfUI --> Application --> Domain <-- Infrastructure
```

- **Domain:** entities (`Goal`, `Milestone`, `GoalAction`, `DailyCheckin`, `ActionLog`, `User`) and interfaces. No framework dependencies.
- **Application:** business rules — progress calculation, milestone completion, onboarding.
- **Infrastructure:** EF Core, repositories, migrations, database encryption and password handling.
- **WpfUI:** MVVM views and view models (CommunityToolkit.Mvvm), localization, theming.

A few decisions worth knowing: progress is **calculated from your check-ins every time it's shown**, not stored as a fixed number — so when you edit or delete an action, the numbers automatically stay correct and can't get out of sync. The daily score uses **what was logged that day**, not the milestone's current action list. Check-ins can exist **without a goal** (`MilestoneId` is nullable), and milestones are **history**, not a single field on the goal.

**Stack:** C# / .NET 8 · WPF + [WPF-UI](https://github.com/lepoco/wpfui) · EF Core + SQLite + SQLCipher · CommunityToolkit.Mvvm · Microsoft.Extensions.DependencyInjection · Serilog · MSTest + Moq + FluentAssertions.

### Known Limitations

The following are known limitations of the current version. They don't block normal use, but they affect how some metrics are calculated.

- **Actions added mid-milestone.** `GoalAction` has no `CreatedAt` field yet, so a new action is evaluated from the milestone's start date rather than the date it was created. As a result, freshly added actions can appear unfulfilled for past periods.
- **Hard delete of actions.** Deleting an action removes its logs from history and recalculates past periods (hard delete, no soft-delete).
- **Execution stability shows `0%` until the first period closes.** Weekly actions are counted only after the calendar week ends (`periodEnd <= todayDate`), to avoid a score drop at the start of the week. Live progress for the current week is shown separately as `X / Y` on the Today screen. Planned: show `—` instead of `0%` when no period has closed yet.

See [`docs/KNOWN_ISSUES.md`](docs/KNOWN_ISSUES.md) for technical details.

## Quick Start

1. Download the latest archive from [Releases](https://github.com/DiaToR777/ProgressApp/releases/latest), unzip, run `ProgressApp.WpfUI.exe`. On first launch you set a username, password, language, and your first goal.
2. Or build from source (Windows, .NET 8 SDK or newer):

```bash
git clone https://github.com/DiaToR777/ProgressApp.git
cd ProgressApp
dotnet run --project ProgressApp.UI/ProgressApp.WpfUI.csproj
```

## Upgrading from v1.x

Starting with `v2.1.0`, legacy `v1.x` entries are migrated automatically into `v2` check-ins when opening an old database.

If a check-in already exists in the current database for the same date, **existing `v2` data takes priority** and is preserved without overwriting. CSV import/export remains removed.


## Roadmap

- [x] Migrate legacy v1.x journal entries into v2 check-ins (`v2.1.0`)
- [x] Fix weekly-action scoring when the Sunday check-in is missed (`v2.1.0`)
- [x] Proportional scoring for short weeks at milestone edges (`v2.1.0`)
- [ ] Multiple goals and multiple milestones per goal
- [ ] Unit tests for services and business logic
- [ ] GitHub Actions CI/CD release pipeline
- [ ] Goal history screen (completed and archived goals)
- [ ] Reminders and notifications

---

## Українською

[⬆ English](#progressapp)

**ProgressApp** — локальний десктопний застосунок для відстеження особистих цілей: ставите ціль, розбиваєте її на етап з конкретними щоденними або тижневими діями, щодня відмічаєте виконане — і бачите свій прогрес. Усі дані зберігаються лише у вас на ПК, у зашифрованій базі SQLite (SQLCipher).

### Можливості

- **Ціль → етап → дії:** одна активна ціль, розбита на етап з обмеженим терміном і діями 1–7 разів на тиждень, редагуються будь-коли.
- **Дві метрики прогресу:** скільки днів етапу минуло та стабільність виконання. Щоденні дії зараховуються того самого дня; тижневі дії (1–6 разів на тиждень) підбиваються в кінці кожного календарного тижня, тому дні відпочинку не знижують оцінку. Живий прогрес за поточний тиждень відображається як `X / Y` на екрані «Сьогодні».
- **Щоденні відмітки:** чекбокси дій, нотатка та оцінка дня. Збереження оновлює запис цього самого дня, тому можна доставити або зняти відмітки пізніше.
- **Завершення етапу:** застосунок пропонує результат (виконано при ≥70% стабільності виконання), а ви обираєте — виконано / не виконано / продовжити на N днів.
- **Heatmap та історія:** heatmap за тиждень/місяць/рік, пофарбований за часткою виконаного плану дня, плюс таблиця історії по днях.
- **Локально й зашифровано:** шифрування SQLCipher; вхід за паролем; зміна пароля в налаштуваннях; автоматична резервна копія `.bak` та оновлення схеми при відкритті старої бази `v1.x`.
- **UI та локалізація:** світла/темна теми, українська та англійська.

### Архітектура та стек

Clean Architecture — залежності напрямлені всередину:

```
WpfUI --> Application --> Domain <-- Infrastructure
```

- **Domain:** сутності (`Goal`, `Milestone`, `GoalAction`, `DailyCheckin`, `ActionLog`, `User`) та інтерфейси. Без залежностей від фреймворків.
- **Application:** бізнес-правила — розрахунок прогресу, завершення етапу, онбординг.
- **Infrastructure:** EF Core, репозиторії, міграції, шифрування БД та робота з паролем.
- **WpfUI:** MVVM-в'ю та в'ю-моделі (CommunityToolkit.Mvvm), локалізація, теми.

Кілька рішень, які варто знати: прогрес **рахується з ваших відміток щоразу під час показу**, а не зберігається як фіксоване число — тому після редагування чи видалення дії цифри самі залишаються правильними й ніколи не «відстають» від реальності. Денна оцінка рахується з дій, які ви реально відмітили **того дня**, а не з поточного списку дій етапу — якщо пізніше додати або видалити дію, оцінки за минулі дні не переписуються. Відмітки можуть існувати **без цілі** (`MilestoneId` nullable), а етапи — це **історія**, а не одне поле на цілі.

**Стек:** C# / .NET 8 · WPF + [WPF-UI](https://github.com/lepoco/wpfui) · EF Core + SQLite + SQLCipher · CommunityToolkit.Mvvm · Microsoft.Extensions.DependencyInjection · Serilog · MSTest + Moq + FluentAssertions.

### Відомі обмеження

Нижче — відомі обмеження поточної версії. Вони не блокують роботу, але впливають на те, як рахуються деякі показники.

- **Дії, додані посеред етапу.** `GoalAction` не має власного `CreatedAt`, тому нова дія оцінюється від дати старту всього етапу, а не від дати її створення. Через це «свіжі» дії можуть виглядати невиконаними за минулі періоди.
- **Фізичне видалення дій.** Видалення дії стирає її логи з історії та перераховує минулі періоди (hard delete, без soft-delete).
- **Стабільність виконання показує `0%`, доки не завершиться перший період.** Тижневі дії потрапляють у показник лише після закінчення календарного тижня (`periodEnd <= todayDate`), щоб оцінка не просідала на початку тижня. Живий прогрес за поточний тиждень відображається окремо як `X / Y` на екрані «Сьогодні». Планується показувати `—` замість `0%`, коли жоден період ще не закрито.

Технічні деталі — у [`docs/KNOWN_ISSUES.md`](docs/KNOWN_ISSUES.md) (англійською).

### Швидкий старт

1. Завантажте останній архів з [Releases](https://github.com/DiaToR777/ProgressApp/releases/latest), розпакуйте, запустіть `ProgressApp.WpfUI.exe`. При першому запуску задаєте ім'я користувача, пароль, мову та першу ціль.
2. Або зберіть з вихідників (Windows, .NET 8 SDK або новіше):

```bash
git clone https://github.com/DiaToR777/ProgressApp.git
cd ProgressApp
dotnet run --project ProgressApp.UI/ProgressApp.WpfUI.csproj
```

### Оновлення з v1.x

Починаючи з `v2.1.0`, старі записи з `v1.x` автоматично переносяться у чекіни `v2` під час відкриття старої бази даних.

Якщо в поточній базі вже є запис за ту саму дату, **пріоритет мають актуальні дані `v2`** — вони залишаються без змін і не перезаписуються. Імпорт/експорт CSV залишається видаленим.


## Roadmap

- [x] Перенесення старих записів v1.x у чекіни v2 (`v2.1.0`)
- [x] Виправити підрахунок тижневих дій, коли пропущено відмітку в неділю (`v2.1.0`)
- [x] Пропорційна оцінка для коротких тижнів на краях етапу (`v2.1.0`)
- [ ] Кілька цілей і кілька етапів на ціль
- [ ] Юніт-тести для сервісів і бізнес-логіки
- [ ] CI/CD-релізний пайплайн через GitHub Actions
- [ ] Екран історії цілей (завершені та архівовані)
- [ ] Нагадування та нотифікації