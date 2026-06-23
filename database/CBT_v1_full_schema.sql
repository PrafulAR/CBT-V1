/*
  CBT v1 Full Schema Script (Base + RBAC + Config + Schedule Extensions)

  Purpose:
  - Fresh installation in one execution.
  - Keeps existing scripts modular and reusable.

  IMPORTANT:
  - This script uses SQLCMD include directives (:r).
  - In SSMS, enable: Query -> SQLCMD Mode
  - Then execute this file.
*/

:r .\CBT_v1_schema.sql
:r .\CBT_v1_rbac_alter.sql
:r .\CBT_v1_config_alter.sql
:r .\CBT_v1_schedule_alter.sql

