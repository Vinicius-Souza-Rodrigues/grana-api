using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructure.Data.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.IdUsuario).IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(r => r.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.TokenHash)
            .IsRequired()
            .HasMaxLength(RefreshToken.TamanhoHash);

        builder.Property(r => r.CriadoEm).IsRequired();

        builder.Property(r => r.ExpiraEm).IsRequired();

        builder.Property(r => r.RevogadoEm).IsConcurrencyToken();

        builder.Ignore(r => r.EstaRevogado);

        builder.HasIndex(r => r.TokenHash).IsUnique();

        builder.HasIndex(r => new { r.IdUsuario, r.RevogadoEm });
    }
}
