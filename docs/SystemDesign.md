# CBT System v1.0 — Full System Design

## Goals & constraints

- **Offline-first / LAN-only**: no internet dependency. All assets served locally.
- **Host deployment**: IIS on host computer; clients use host IP in browser.
- **Concurrent students**: multiple simultaneous test sessions.
- **Strict stack**: C# + ASP.NET + SQL Server, frontend HTML/CSS/JS.
- **Modular system**: Administrator, Student/Learning, Examination, Results, Analysis.

## High-level architecture

### Application style

- **ASP.NET MVC** for routing and hosting pages.
- **JSON API endpoints** used by static **HTML/CSS/JS** in `wwwroot` for dynamic exam UI.
- **SQL Server** is the system of record.

### Security model

- **Admin authentication**:
  - Admin password stored as **salted password hash** (PBKDF2).
  - Admin features require authenticated admin session.
- **Student authentication**:
  - Student password stored as **salted password hash** (PBKDF2).
  - Student features require authenticated student session.
- **LAN note**: TLS is optional for LAN but recommended; IIS can host HTTPS using self-signed cert if needed.

### Concurrency & integrity

- Each test attempt is a row in `Tests` with status: `InProgress` → `Submitted`.
- Question set is persisted in `TestQuestions` at test start to prevent mid-test changes and to support results/review.
- Student actions update `StudentAnswers` with **upsert** semantics.

## Modules

### 1) Administrator Module

Screens:
- Admin Login
- Branch/Subject/Syllabus/Section/Chapter management
- Question bank CRUD + validation
- Bulk upload (Excel template + import to Pending + approval)
- Backup/Restore (host-only admin operation)

Key rules:
- Questions created via UI are **Approved** immediately.
- Bulk uploaded questions are **PendingApproval** until admin approves.

### 2) Student / Learning Module

Screens:
- Student registration
- Student login
- Learning test setup (choose subject/chapter filters, duration 5/15/30/60 minutes, question count)
- Run learning test (same exam engine UI)

Learning tests are stored just like exams (they are still tests) but tagged `Mode = Learning`.

### 3) Examination Module

Exam flow:
1. Student selects exam config (subject/chapter, number of questions, duration)
2. System creates `Tests` row (InProgress)
3. System selects random questions and writes `TestQuestions`
4. UI displays one-by-one with:
   - Options A/B/C/D
   - Navigation panel
   - **Status colours**:
     - **Red**: not visited / not attempted
     - **Yellow**: marked for review
     - **Green**: answered (submitted)
   - Real-time stats: Answered / Not Answered / Marked for Review
5. On submit (manual or timer expiry):
   - lock test (status Submitted)
   - compute result
   - store in `Results`

### 4) Result Module

Output after submission:
- Score
- Correct / Wrong / Unattempted
- Time taken
- Review of questions + correct answers (configurable; default enabled for learning, optional for exams)

### 5) Student Performance Analysis Module

Analytics:
- Chapter-wise performance
- Subject-wise performance
- Accuracy %
- Test history & trends

## Data model (tables + relationships)

Core master data hierarchy:

- `Branches` 1→* `Subjects`
- `Subjects` 1→* `Syllabus`
- `Syllabus` 1→* `Sections`
- `Sections` 1→* `Chapters`
- `Chapters` 1→* `Questions`

Testing/exam entities:

- `Students` 1→* `Tests`
- `Tests` 1→* `TestQuestions`
- `TestQuestions` 1→* `StudentAnswers`
- `Tests` 1→1 `Results` (computed at submission)

Bulk upload workflow:

- `QuestionUploads` header (one upload batch)
- `QuestionUploadItems` detail rows (each question line item)

Analysis:

- `PerformanceSnapshots` (optional materialized analytics per student/test/day)
  - This is optional; the v1.0 system can compute analytics via queries/views.

## Question structure

Fields:
- QuestionText
- OptionA/OptionB/OptionC/OptionD
- CorrectAnswer (A/B/C/D)
- ChapterId
- Difficulty (1..5)
- Status: PendingApproval / Approved / Rejected

Validation before accepting:
- QuestionText not empty
- All options non-empty
- CorrectAnswer ∈ {A,B,C,D}
- Options are not duplicates (normalized compare)
- Chapter exists

## Random question selection logic (SQL-efficient)

Selection input:
- filters: `SubjectId` or `ChapterIds`, `Difficulty` (optional), only `Approved=1`.
- count: `N`

Approach:
- Use `ORDER BY NEWID()` for simplicity in v1.0 with proper indexing on `Questions(ChapterId, IsApproved, Difficulty)`.
- For very large banks, prefer:
  - pre-filter into temp table then sample,
  - or use a persisted random key column (not required for v1.0).

Persist selection:
- Insert selected `QuestionId`s into `TestQuestions` with `SequenceNo`.

## Timer logic (offline-safe)

Server is the source of truth:
- `Tests.StartedAtUtc`, `Tests.DurationSeconds`.
- Remaining time = `DurationSeconds - (NowUtc - StartedAtUtc)`.

Client:
- JS countdown for UX.
- Periodic sync (e.g., every 30s) to correct drift.

Submit:
- If time expired, server rejects further answer changes and auto-submits.

## Answer tracking (Red/Yellow/Green)

Per question in a test:
- `Visited` (bool)
- `MarkedForReview` (bool)
- `SelectedOption` nullable (A/B/C/D)

Colour mapping:
- **Green**: SelectedOption is not null AND not MarkedForReview
- **Yellow**: MarkedForReview = 1 (regardless of selected option)
- **Red**: SelectedOption is null AND not MarkedForReview

Stats:
- Answered = SelectedOption not null AND MarkedForReview = 0
- Marked = MarkedForReview = 1
- Not Answered = SelectedOption is null AND MarkedForReview = 0

Persistence:
- `StudentAnswers` row per `TestQuestionId` (upsert).

## Result calculation

For a submitted test:
- Correct = count where `SelectedOption = Questions.CorrectAnswer`
- Wrong = count where `SelectedOption is not null` and not equal
- Unattempted = count where `SelectedOption is null`
- Score = Correct (v1.0) (extendable to negative marking later)
- TimeTakenSeconds = min(DurationSeconds, SubmittedAt - StartedAt)

## UI screen map (government CBT style)

Main menu:
- Administrator Menu
- Learning Menu
- Examination Menu
- Result Menu
- Student Analysis

Exam screen layout:
- Header: Test name, timer, student name
- Left/Main: current question + options
- Right: navigation palette (grid of question numbers with colour badges)
- Footer: Previous, Next, Save, Mark for Review, Clear Response, Submit

## LAN Deployment (IIS) — target shape

Host machine:
- Windows + IIS + ASP.NET Hosting Bundle (for the chosen runtime)
- SQL Server installed locally (same host)
- App deployed as IIS site (e.g., `CBT`)

Binding:
- HTTP on port 80 (or custom port)
- Access from clients: `http://<HOST-IP>/`

Network:
- Ensure Windows Firewall allows inbound port 80/443.
- Ensure host IP is static or DHCP reservation.

Database:
- SQL Server authentication mode as desired (Windows auth recommended on host).
- Connection string points to host SQL instance.

Backup/Restore:
- Admin UI calls server endpoints that execute SQL backup/restore commands to a configured folder (host-only permission).

