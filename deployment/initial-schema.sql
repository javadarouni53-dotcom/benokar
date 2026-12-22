CREATE TABLE [ActivityDetails] (
    [WorkItemId] int NOT NULL IDENTITY,
    [SourceKey] nvarchar(600) NOT NULL,
    [Json] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ActivityDetails] PRIMARY KEY ([WorkItemId])
);
GO


CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [DisplayName] nvarchar(100) NOT NULL,
    [Department] nvarchar(100) NOT NULL,
    [ManagerId] nvarchar(max) NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [CalendarEvents] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(4000) NOT NULL,
    [Location] nvarchar(300) NOT NULL,
    [OwnerId] nvarchar(450) NOT NULL,
    [Start] datetime2 NOT NULL,
    [End] datetime2 NOT NULL,
    [AllDay] bit NOT NULL,
    [IsPrivate] bit NOT NULL,
    [Completed] bit NOT NULL,
    [Color] nvarchar(20) NOT NULL,
    [Version] int NOT NULL,
    CONSTRAINT [PK_CalendarEvents] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [DeskDocuments] (
    [OwnerId] nvarchar(450) NOT NULL,
    [Json] nvarchar(max) NOT NULL,
    [Version] int NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_DeskDocuments] PRIMARY KEY ([OwnerId])
);
GO


CREATE TABLE [DeskFiles] (
    [Id] nvarchar(32) NOT NULL,
    [OwnerId] nvarchar(450) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [Size] bigint NOT NULL,
    CONSTRAINT [PK_DeskFiles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [OfficeCatalogs] (
    [Id] int NOT NULL IDENTITY,
    [Json] nvarchar(max) NOT NULL,
    [Version] int NOT NULL,
    CONSTRAINT [PK_OfficeCatalogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Referrals] (
    [Id] int NOT NULL IDENTITY,
    [WorkItemId] int NOT NULL,
    [FromId] nvarchar(max) NOT NULL,
    [ToId] nvarchar(max) NOT NULL,
    [Pending] bit NOT NULL,
    CONSTRAINT [PK_Referrals] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [WorkItems] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [OwnerId] nvarchar(450) NOT NULL,
    [AssigneeId] nvarchar(max) NOT NULL,
    [HolderId] nvarchar(450) NOT NULL,
    [IsPrivate] bit NOT NULL,
    [ParentId] int NULL,
    [Priority] int NOT NULL,
    [DueDate] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [Status] int NOT NULL,
    [Version] int NOT NULL,
    [Quality] int NULL,
    CONSTRAINT [PK_WorkItems] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [WorkEvent] (
    [Id] int NOT NULL IDENTITY,
    [WorkItemId] int NOT NULL,
    [ActorId] nvarchar(max) NOT NULL,
    [Action] nvarchar(max) NOT NULL,
    [Note] nvarchar(max) NOT NULL,
    [At] datetime2 NOT NULL,
    [Minutes] int NOT NULL,
    CONSTRAINT [PK_WorkEvent] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WorkEvent_WorkItems_WorkItemId] FOREIGN KEY ([WorkItemId]) REFERENCES [WorkItems] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [WorkFile] (
    [Id] int NOT NULL IDENTITY,
    [WorkItemId] int NOT NULL,
    [Name] nvarchar(max) NOT NULL,
    [StoredName] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_WorkFile] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WorkFile_WorkItems_WorkItemId] FOREIGN KEY ([WorkItemId]) REFERENCES [WorkItems] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [WorkStage] (
    [Id] int NOT NULL IDENTITY,
    [WorkItemId] int NOT NULL,
    [PersonId] nvarchar(max) NOT NULL,
    [Kind] nvarchar(max) NOT NULL,
    [StartedAt] datetime2 NOT NULL,
    [EndedAt] datetime2 NULL,
    CONSTRAINT [PK_WorkStage] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WorkStage_WorkItems_WorkItemId] FOREIGN KEY ([WorkItemId]) REFERENCES [WorkItems] ([Id]) ON DELETE CASCADE
);
GO


CREATE UNIQUE INDEX [IX_ActivityDetails_SourceKey] ON [ActivityDetails] ([SourceKey]);
GO


CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO


CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO


CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO


CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO


CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO


CREATE INDEX [IX_CalendarEvents_Start] ON [CalendarEvents] ([Start]);
GO


CREATE INDEX [IX_DeskFiles_OwnerId] ON [DeskFiles] ([OwnerId]);
GO


CREATE INDEX [IX_WorkEvent_WorkItemId] ON [WorkEvent] ([WorkItemId]);
GO


CREATE INDEX [IX_WorkFile_WorkItemId] ON [WorkFile] ([WorkItemId]);
GO


CREATE INDEX [IX_WorkItems_HolderId] ON [WorkItems] ([HolderId]);
GO


CREATE INDEX [IX_WorkItems_OwnerId] ON [WorkItems] ([OwnerId]);
GO


CREATE INDEX [IX_WorkStage_WorkItemId] ON [WorkStage] ([WorkItemId]);
GO
