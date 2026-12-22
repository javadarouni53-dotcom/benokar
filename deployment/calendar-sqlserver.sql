IF OBJECT_ID(N'dbo.CalendarEvents', N'U') IS NULL
BEGIN
 CREATE TABLE [dbo].[CalendarEvents] (
 [Id] int IDENTITY NOT NULL PRIMARY KEY, [Title] nvarchar(200) NOT NULL,
 [Description] nvarchar(4000) NOT NULL, [Location] nvarchar(300) NOT NULL,
 [OwnerId] nvarchar(450) NOT NULL, [Start] datetime2 NOT NULL, [End] datetime2 NOT NULL,
 [AllDay] bit NOT NULL, [IsPrivate] bit NOT NULL, [Completed] bit NOT NULL,
 [Color] nvarchar(20) NOT NULL, [Version] int NOT NULL);
 CREATE INDEX [IX_CalendarEvents_Start] ON [dbo].[CalendarEvents] ([Start]);
END;
IF OBJECT_ID(N'dbo.DeskDocuments', N'U') IS NULL
 CREATE TABLE [dbo].[DeskDocuments] ([OwnerId] nvarchar(450) NOT NULL PRIMARY KEY,[Json] nvarchar(max) NOT NULL,[Version] int NOT NULL,[UpdatedAt] datetime2 NOT NULL);
IF OBJECT_ID(N'dbo.DeskFiles', N'U') IS NULL
BEGIN
 CREATE TABLE [dbo].[DeskFiles] ([Id] nvarchar(32) NOT NULL PRIMARY KEY,[OwnerId] nvarchar(450) NOT NULL,[Name] nvarchar(255) NOT NULL,[Size] bigint NOT NULL);
 CREATE INDEX [IX_DeskFiles_OwnerId] ON [dbo].[DeskFiles] ([OwnerId]);
END;
IF OBJECT_ID(N'dbo.ActivityDetails', N'U') IS NULL
BEGIN
 CREATE TABLE [dbo].[ActivityDetails] ([WorkItemId] int NOT NULL PRIMARY KEY,[SourceKey] nvarchar(600) NOT NULL,[Json] nvarchar(max) NOT NULL);
 CREATE UNIQUE INDEX [IX_ActivityDetails_SourceKey] ON [dbo].[ActivityDetails] ([SourceKey]);
END;
IF OBJECT_ID(N'dbo.OfficeCatalogs', N'U') IS NULL
 CREATE TABLE [dbo].[OfficeCatalogs] ([Id] int NOT NULL PRIMARY KEY,[Json] nvarchar(max) NOT NULL,[Version] int NOT NULL);
