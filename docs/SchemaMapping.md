# Existing Schema ↔ Mentor Sample Mapping

## Source sample tables analyzed

- `trade_table.xlsx` (`Trade`)
- `subject_table.xlsx` (`Subjects`)
- `syllabus_table.xlsx` (`Sheet1`)
- `merged_sheet.xlsx` (`Sheet1`)

## Mapping

- **Sample `TRADE_ID`, `TRADE_NAME`** ↔ **Current `Branches.BranchId`, `Branches.BranchName`**
  - Rationale: existing system already uses top-level academic grouping (`Branches`) equivalent to trade/program.

- **Sample `SUBJECT_ID`, `SUBJECT_NAME`, marks columns** ↔ **Current `Subjects.SubjectId`, `Subjects.SubjectName`**
  - Existing DB does not yet store marks columns (`EXTERNAL_MARKS`, `INTERNAL_MARKS`, etc.). These are optional extensions for exam policy/reporting and are not required for current CBT flow.

- **Sample `SYLLABUS_ID`, `SYLLABUS_YEAR`, `SYLLABUS_DESCRIPTION`** ↔ **Current `Syllabi.SyllabusId`, `Syllabi.SyllabusName` + `Sections`/`Chapters`**
  - Existing model already normalizes content into Syllabus -> Section -> Chapter. `SYLLABUS_DESCRIPTION` maps naturally into chapter-level text content.

- **Sample question sheet (`QUESTION_DESCRIPTION_L1/L2`, `CH_A..D`, `CORRECT_ANSWER`)** ↔ **Current `Questions`**
  - `QUESTION_DESCRIPTION_L1` -> `QuestionText`
  - `QUESTION_DESCRIPTION_L2` can be appended into `QuestionText` in importer (future enhancement)
  - `CH_A/B/C/D` -> `OptionA/B/C/D`
  - `CORRECT_ANSWER` -> `CorrectAnswer`
  - `TRADE_ID/SUBJECT_ID/SYLLABUS_ID` are represented through current FK chain:
    `Questions.ChapterId -> Chapters -> Sections -> Syllabi -> Subjects -> Branches`

## Missing pieces required for requested enhancement

- RBAC tables are missing:
  - `Roles`
  - `UserAccounts`
  - `UserRoles`

- Guest/faculty moderation queue is missing:
  - `PendingQuestions` with status workflow (`Pending`, `Approved`, `Rejected`)

## Minimal-change strategy used

- Keep all existing tables and columns.
- Add new workflow/role tables using incremental script:
  - `database/CBT_v1_rbac_alter.sql`
- Keep existing `Questions` as final approved question bank (no data loss, no breakage).

