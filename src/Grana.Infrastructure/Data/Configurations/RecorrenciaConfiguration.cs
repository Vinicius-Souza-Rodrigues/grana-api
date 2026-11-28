using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infraestructure.Data.Configurations;

public sealed class RecorrenciaConfiguration : IEntityTypeConfiguration<Recorrencia>
{
    public void Configure(EntityTypeBuilder<Recorrencia> builder)
    {
        builder.ToTable("recorrencias");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.IdUsuario).IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(r => r.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.Valor).IsRequired();

        builder.Property(r => r.DiaDoMes).IsRequired();

        builder.Property(r => r.DataInicio).IsRequired();

        builder.Property(r => r.Descricao).HasMaxLength(Lancamento.TamanhoMaximoDescricao);

        builder.Property(r => r.Ativa).IsRequired();

        builder.Property(r => r.UltimaDataGerada);

        builder.Property(r => r.CriadoEm).IsRequired();

        builder.HasIndex(r => new { r.IdUsuario, r.Ativa });

        builder.HasOne(r => r.Conta)
            .WithMany()
            .HasForeignKey(r => r.IdConta)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Categoria)
            .WithMany()
            .HasForeignKey(r => r.IdCategoria)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
