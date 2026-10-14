-- Workspace Profesional / Enterprise
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Workspaces')
BEGIN
    CREATE TABLE [Workspaces] (
        [IdWorkspace] int NOT NULL IDENTITY,
        [Nombre] nvarchar(120) NOT NULL,
        [IdUsuarioOwner] nvarchar(450) NOT NULL,
        [IdRed] int NULL,
        [IdMicrored] int NULL,
        [IdIpress] int NULL,
        [Activo] bit NOT NULL,
        [FechaCreacion] datetime2 NOT NULL,
        CONSTRAINT [PK_Workspaces] PRIMARY KEY ([IdWorkspace]),
        CONSTRAINT [FK_Workspaces_IpressList_IdIpress] FOREIGN KEY ([IdIpress]) REFERENCES [IpressList] ([IdIpress]),
        CONSTRAINT [FK_Workspaces_Microredes_IdMicrored] FOREIGN KEY ([IdMicrored]) REFERENCES [Microredes] ([IdMicrored]),
        CONSTRAINT [FK_Workspaces_Redes_IdRed] FOREIGN KEY ([IdRed]) REFERENCES [Redes] ([IdRed])
    );
    CREATE UNIQUE INDEX [IX_Workspaces_IdUsuarioOwner] ON [Workspaces] ([IdUsuarioOwner]);
    CREATE INDEX [IX_Workspaces_IdIpress] ON [Workspaces] ([IdIpress]);
    CREATE INDEX [IX_Workspaces_IdMicrored] ON [Workspaces] ([IdMicrored]);
    CREATE INDEX [IX_Workspaces_IdRed] ON [Workspaces] ([IdRed]);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ProfesionalSuscripciones')
BEGIN
    CREATE TABLE [ProfesionalSuscripciones] (
        [IdWorkspace] int NOT NULL,
        [Plan] nvarchar(30) NOT NULL,
        [Estado] nvarchar(20) NOT NULL,
        [EsGratis] bit NOT NULL,
        [FechaInicio] datetime2 NULL,
        [FechaFin] datetime2 NULL,
        [MontoMensual] decimal(10,2) NOT NULL,
        [Moneda] nvarchar(3) NOT NULL,
        [Notas] nvarchar(500) NULL,
        [FechaActualizacion] datetime2 NOT NULL,
        CONSTRAINT [PK_ProfesionalSuscripciones] PRIMARY KEY ([IdWorkspace]),
        CONSTRAINT [FK_ProfesionalSuscripciones_Workspaces_IdWorkspace] FOREIGN KEY ([IdWorkspace]) REFERENCES [Workspaces] ([IdWorkspace]) ON DELETE CASCADE
    );
END
GO

IF COL_LENGTH('AspNetUsers', 'IdWorkspace') IS NULL
    ALTER TABLE [AspNetUsers] ADD [IdWorkspace] int NULL;
GO

IF COL_LENGTH('HisImportaciones', 'IdWorkspace') IS NULL
    ALTER TABLE [HisImportaciones] ADD [IdWorkspace] int NULL;
GO

IF COL_LENGTH('HisNominalStaging', 'IdWorkspace') IS NULL
    ALTER TABLE [HisNominalStaging] ADD [IdWorkspace] int NULL;
GO

IF COL_LENGTH('HisPacientesStaging', 'IdWorkspace') IS NULL
    ALTER TABLE [HisPacientesStaging] ADD [IdWorkspace] int NULL;
GO

IF COL_LENGTH('HisPersonalStaging', 'IdWorkspace') IS NULL
    ALTER TABLE [HisPersonalStaging] ADD [IdWorkspace] int NULL;
GO

IF COL_LENGTH('HisRegistradoresStaging', 'IdWorkspace') IS NULL
    ALTER TABLE [HisRegistradoresStaging] ADD [IdWorkspace] int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AspNetUsers_IdWorkspace' AND object_id = OBJECT_ID('AspNetUsers'))
    CREATE UNIQUE INDEX [IX_AspNetUsers_IdWorkspace] ON [AspNetUsers] ([IdWorkspace]) WHERE [IdWorkspace] IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HisNominalStaging_IdWorkspace' AND object_id = OBJECT_ID('HisNominalStaging'))
    CREATE INDEX [IX_HisNominalStaging_IdWorkspace] ON [HisNominalStaging] ([IdWorkspace]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_AspNetUsers_Workspaces_IdWorkspace')
    ALTER TABLE [AspNetUsers] ADD CONSTRAINT [FK_AspNetUsers_Workspaces_IdWorkspace] FOREIGN KEY ([IdWorkspace]) REFERENCES [Workspaces] ([IdWorkspace]) ON DELETE SET NULL;
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260807220252_WorkspaceProfesionalEnterprise')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (N'20260807220252_WorkspaceProfesionalEnterprise', N'8.0.0');
GO
