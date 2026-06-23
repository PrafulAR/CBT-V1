/*
  CBT v1 incremental script - Home branding configuration
*/

SET NOCOUNT ON;

IF OBJECT_ID('dbo.tbl_config', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.tbl_config (
    slno        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl_config PRIMARY KEY,
    compname    NVARCHAR(200) NULL,
    tagline     NVARCHAR(500) NULL,
    image_path  NVARCHAR(500) NULL,
    title_image_path NVARCHAR(500) NULL
  );
END
GO

IF COL_LENGTH('dbo.tbl_config', 'title_image_path') IS NULL
BEGIN
  ALTER TABLE dbo.tbl_config
    ADD title_image_path NVARCHAR(500) NULL;
END
GO

