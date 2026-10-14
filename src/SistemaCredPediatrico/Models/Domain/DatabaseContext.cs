using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SistemaCredPediatrico.Models.Domain.His;

using SistemaCredPediatrico.Models.Domain.Fed;

namespace SistemaCredPediatrico.Models.Domain;

public class DatabaseContext : IdentityDbContext<ApplicationUser>
{
    public DatabaseContext(DbContextOptions<DatabaseContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── Paciente ─────────────────────────────────────
        builder.Entity<Paciente>(e =>
        {
            e.HasIndex(p => p.Dni);
            e.HasIndex(p => p.HisIdPaciente).IsUnique().HasFilter("[HisIdPaciente] IS NOT NULL");
            e.HasIndex(p => p.EsDuplicadoDni);
            e.HasIndex(p => p.IdIpress);
            e.HasIndex(p => p.FechaNacimiento);

            e.HasOne(p => p.PacienteReferenciaDuplicado)
             .WithMany()
             .HasForeignKey(p => p.IdPacienteReferenciaDuplicado)
             .OnDelete(DeleteBehavior.NoAction);

            e.Property(p => p.FechaRegistro)
             .HasDefaultValueSql("GETDATE()");
        });

        builder.Entity<ControlIntegrado>(e =>
        {
            e.HasIndex(c => new { c.HisIdCita, c.HisCodigoItem, c.IdPaciente })
             .IsUnique()
             .HasFilter("[HisIdCita] IS NOT NULL");
            e.HasIndex(c => c.IdPaciente);
            e.HasIndex(c => new { c.IdPaciente, c.FechaControl });
            e.HasIndex(c => new { c.Realizado, c.FechaControl });
            e.HasIndex(c => c.FechaControl);

            e.HasOne(c => c.Paciente)
             .WithMany(p => p.ControlIntegradoList)
             .HasForeignKey(c => c.IdPaciente)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HisEstablecimiento>(e =>
        {
            e.Property(h => h.IdEstablecimientoHis).ValueGeneratedNever();
            e.HasOne(h => h.Ipress)
             .WithMany()
             .HasForeignKey(h => h.IdIpress)
             .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<HisPacienteStaging>(e =>
        {
            e.HasKey(p => new { p.IdImportacion, p.IdPacienteHis });
            e.Property(p => p.IdPacienteHis).ValueGeneratedNever();
            e.HasIndex(p => p.IdImportacion);
        });

        builder.Entity<HisPersonalStaging>(e =>
        {
            e.HasKey(p => new { p.IdImportacion, p.IdPersonalHis });
            e.Property(p => p.IdPersonalHis).ValueGeneratedNever();
            e.HasIndex(p => p.IdImportacion);
        });

        builder.Entity<HisRegistradorStaging>(e =>
        {
            e.HasKey(r => new { r.IdImportacion, r.IdRegistradorHis });
            e.Property(r => r.IdRegistradorHis).ValueGeneratedNever();
            e.HasIndex(r => r.IdImportacion);
        });

        builder.Entity<HisCatalogoItem>(e =>
            e.HasIndex(c => new { c.Categoria, c.Codigo }).IsUnique());

        builder.Entity<HisNominalStaging>(e =>
        {
            e.HasIndex(n => n.IdImportacion);
            e.HasIndex(n => new { n.IdImportacion, n.Procesado });
            e.HasIndex(n => n.IdPacienteHis);
            e.HasIndex(n => n.FechaAtencion);
            e.HasIndex(n => n.IdWorkspace);
        });

        builder.Entity<AtencionProduccion>(e =>
        {
            e.HasIndex(a => a.HisIdCita).IsUnique();
            e.HasIndex(a => a.FechaAtencion);
            e.HasIndex(a => new { a.IdIpress, a.FechaAtencion });
            e.HasIndex(a => new { a.IdMicrored, a.FechaAtencion });
            e.HasIndex(a => a.IdPersonalHis);
        });

        builder.Entity<CredAlertaPaciente>(e =>
        {
            e.HasIndex(a => new { a.IdPaciente, a.FechaProgramada });
            e.HasIndex(a => new { a.IdIpress, a.FechaProgramada });
            e.HasIndex(a => new { a.IdMicrored, a.FechaProgramada });
            e.HasIndex(a => new { a.IdRed, a.FechaProgramada });
            e.HasIndex(a => new { a.Realizado, a.FechaProgramada });
            e.HasIndex(a => new { a.IdPaciente, a.GrupoEdad, a.NumeroControl, a.TipoProgramacion }).IsUnique();

            e.HasOne(a => a.Paciente)
             .WithMany()
             .HasForeignKey(a => a.IdPaciente)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CredResumenPaciente>(e =>
        {
            e.HasOne(r => r.Paciente)
             .WithOne()
             .HasForeignKey<CredResumenPaciente>(r => r.IdPaciente)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CredResumenMensual>(e =>
        {
            e.HasIndex(r => new { r.Anio, r.Mes, r.IdIpress, r.IdMicrored, r.IdRed }).IsUnique();
            e.HasIndex(r => new { r.Anio, r.Mes, r.IdIpress });
            e.HasIndex(r => new { r.Anio, r.Mes, r.IdMicrored });
            e.HasIndex(r => new { r.Anio, r.Mes, r.IdRed });
        });

        builder.Entity<FedPadronImportacion>(e =>
        {
            e.HasKey(p => p.IdImportacion);
            e.HasIndex(p => p.Activo);
            e.HasIndex(p => p.FechaCarga);
        });

        builder.Entity<FedPadronNino>(e =>
        {
            e.HasKey(n => n.IdPadron);
            e.HasIndex(n => n.IdImportacion);
            e.HasIndex(n => new { n.IdImportacion, n.EsDenominadorFed });
            e.HasIndex(n => n.NumeroDocumento);
            e.HasIndex(n => n.FechaNacimiento);

            e.HasOne(n => n.Importacion)
             .WithMany(p => p.Ninos)
             .HasForeignKey(n => n.IdImportacion)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Microred>(e =>
        {
            e.HasOne(m => m.Red)
             .WithMany(r => r.Microredes)
             .HasForeignKey(m => m.IdRed)
             .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Ipress>(e =>
        {
            e.HasOne(i => i.Microred)
             .WithMany(m => m.IpressList)
             .HasForeignKey(i => i.IdMicrored)
             .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Paciente>(e =>
        {
            e.HasOne(p => p.Ipress)
             .WithMany(i => i.Pacientes)
             .HasForeignKey(p => p.IdIpress)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(p => p.TipoDocumento)
             .WithMany(t => t.Pacientes)
             .HasForeignKey(p => p.IdTipoDocumento)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TipoDocumento>().HasData(
            new TipoDocumento { IdTipoDocumento = 1, AbrevTipoDoc = "DNI", DescripcionTipoDocumento = "Documento Nacional de Identidad" },
            new TipoDocumento { IdTipoDocumento = 2, AbrevTipoDoc = "CE", DescripcionTipoDocumento = "Carnet de Extranjería" },
            new TipoDocumento { IdTipoDocumento = 3, AbrevTipoDoc = "PASS", DescripcionTipoDocumento = "Pasaporte" },
            new TipoDocumento { IdTipoDocumento = 4, AbrevTipoDoc = "DIE", DescripcionTipoDocumento = "Documento de Identidad Extranjero" },
            new TipoDocumento { IdTipoDocumento = 5, AbrevTipoDoc = "S/ DOCUMENTO", DescripcionTipoDocumento = "No sabe" },
            new TipoDocumento { IdTipoDocumento = 6, AbrevTipoDoc = "CNV", DescripcionTipoDocumento = "Certificado de Nacido Vivo" }
        );

        builder.Entity<IndicadorBucalMeta>(e =>
        {
            e.HasIndex(m => new { m.Anio, m.IdRed, m.IdMeta }).IsUnique();
            e.HasIndex(m => new { m.Anio, m.ClaveGrafico, m.ClaveCategoria });
        });

        builder.Entity<FedDistritoQuintil>(e =>
        {
            e.HasIndex(d => d.UbigeoDistrito).IsUnique();
            e.HasIndex(d => d.Quintil);
        });

        builder.Entity<Models.Domain.Saas.RedSuscripcion>(e =>
        {
            e.HasOne(s => s.Red)
                .WithOne()
                .HasForeignKey<Models.Domain.Saas.RedSuscripcion>(s => s.IdRed)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Models.Domain.Saas.RedPago>(e =>
        {
            e.HasIndex(p => p.Estado);
            e.HasIndex(p => new { p.IdRed, p.FechaRegistro });
            e.HasIndex(p => new { p.IdWorkspace, p.FechaRegistro });
            e.HasIndex(p => p.ReferenciaOperacion);
            e.HasOne(p => p.Red)
                .WithMany()
                .HasForeignKey(p => p.IdRed)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);
            e.HasOne<Models.Domain.Saas.Workspace>()
                .WithMany()
                .HasForeignKey(p => p.IdWorkspace)
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired(false);
        });

        builder.Entity<Models.Domain.Saas.Workspace>(e =>
        {
            e.HasIndex(w => w.IdUsuarioOwner).IsUnique();
        });

        builder.Entity<ApplicationUser>(e =>
        {
            e.HasOne(u => u.Workspace)
                .WithOne(w => w.UsuarioOwner)
                .HasForeignKey<ApplicationUser>(u => u.IdWorkspace)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Models.Domain.Saas.ProfesionalSuscripcion>(e =>
        {
            e.HasOne(s => s.Workspace)
                .WithOne(w => w.Suscripcion)
                .HasForeignKey<Models.Domain.Saas.ProfesionalSuscripcion>(s => s.IdWorkspace)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public DbSet<TipoDocumento> TiposDocumento { get; set; }
    public DbSet<Paciente> Pacientes { get; set; }
    public DbSet<ControlIntegrado> ControlIntegrados { get; set; }
    public DbSet<Hemoglobina> Hemoglobinas { get; set; }
    public DbSet<Red> Redes { get; set; }
    public DbSet<Microred> Microredes { get; set; }
    public DbSet<Ipress> IpressList { get; set; }
    public DbSet<HisImportacion> HisImportaciones { get; set; }
    public DbSet<HisPacienteStaging> HisPacientesStaging { get; set; }
    public DbSet<HisPersonalStaging> HisPersonalStaging { get; set; }
    public DbSet<HisRegistradorStaging> HisRegistradoresStaging { get; set; }
    public DbSet<HisNominalStaging> HisNominalStaging { get; set; }
    public DbSet<HisEstablecimiento> HisEstablecimientos { get; set; }
    public DbSet<HisCatalogoUps> HisCatalogoUps { get; set; }
    public DbSet<HisCatalogoCpms> HisCatalogoCpms { get; set; }
    public DbSet<HisCatalogoItem> HisCatalogoItems { get; set; }
    public DbSet<HisMaestrosCarga> HisMaestrosCargas { get; set; }
    public DbSet<AtencionProduccion> AtencionesProduccion { get; set; }
    public DbSet<CredAlertaPaciente> CredAlertasPaciente { get; set; }
    public DbSet<CredResumenPaciente> CredResumenesPaciente { get; set; }
    public DbSet<CredResumenMensual> CredResumenesMensuales { get; set; }
    public DbSet<FedPadronImportacion> FedPadronImportaciones { get; set; }
    public DbSet<FedPadronNino> FedPadronNinos { get; set; }
    public DbSet<FedDistritoQuintil> FedDistritosQuintil { get; set; }
    public DbSet<IndicadorBucalMeta> IndicadorBucalMetas { get; set; }
    public DbSet<Models.Domain.Saas.RedSuscripcion> RedSuscripciones { get; set; }
    public DbSet<Models.Domain.Saas.RedPago> RedPagos { get; set; }
    public DbSet<Models.Domain.Saas.SaasConfiguracionPago> SaasConfiguracionPagos { get; set; }
    public DbSet<Models.Domain.Saas.Workspace> Workspaces { get; set; }
    public DbSet<Models.Domain.Saas.ProfesionalSuscripcion> ProfesionalSuscripciones { get; set; }
}