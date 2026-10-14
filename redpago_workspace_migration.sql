-- Pagos plan Profesional: RedPagos.IdRed nullable + IdWorkspace
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'RedPagos') AND name = N'IdWorkspace'
)
BEGIN
    ALTER TABLE [RedPagos] ADD [IdWorkspace] int NULL;
END
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'RedPagos') AND name = N'IdRed' AND is_nullable = 0
)
BEGIN
    ALTER TABLE [RedPagos] ALTER COLUMN [IdRed] int NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_RedPagos_IdWorkspace_FechaRegistro' AND object_id = OBJECT_ID(N'RedPagos')
)
BEGIN
    CREATE INDEX [IX_RedPagos_IdWorkspace_FechaRegistro] ON [RedPagos] ([IdWorkspace], [FechaRegistro]);
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RedPagos_Workspaces_IdWorkspace'
)
BEGIN
    ALTER TABLE [RedPagos] ADD CONSTRAINT [FK_RedPagos_Workspaces_IdWorkspace]
        FOREIGN KEY ([IdWorkspace]) REFERENCES [Workspaces] ([IdWorkspace]) ON DELETE CASCADE;
END
GO

-- Tarifa pública plan Profesional
UPDATE [ProfesionalSuscripciones]
SET [MontoMensual] = 10.00
WHERE [MontoMensual] <> 10.00 OR [MontoMensual] IS NULL;
GO
