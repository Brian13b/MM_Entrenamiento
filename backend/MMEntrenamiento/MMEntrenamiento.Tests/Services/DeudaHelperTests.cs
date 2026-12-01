using System;
using FluentAssertions;
using Xunit;
using MMEntrenamiento.Application.Services;

namespace MMEntrenamiento.Tests.Services
{
    public class DeudaHelperTests
    {
        private static readonly DateTime AltaVieja = new(2026, 1, 1);

        [Fact]
        public void Gracia_SinPagoNoviembre_DebeNoviembre()
        {
            var r = DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 1), AltaVieja, false, false);
            r.Should().Be((11, 2026));
        }

        [Fact]
        public void Gracia_ConPagoNoviembre_NoDebeNada()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 1), AltaVieja, false, true)
                .Should().BeNull();
        }

        [Fact]
        public void PostGracia_DebeNoviembreYDiciembre_DevuelveElMasViejo()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 20), AltaVieja, false, false)
                .Should().Be((11, 2026));
        }

        [Fact]
        public void PostGracia_PagoNoviembreSinPagoDiciembre_DebeDiciembre()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 20), AltaVieja, false, true)
                .Should().Be((12, 2026));
        }

        [Fact]
        public void PostGracia_PagoDiciembreSinPagoNoviembre_SigueDebiendoNoviembre()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 20), AltaVieja, true, false)
                .Should().Be((11, 2026));
        }

        [Fact]
        public void AlumnoNuevoDelMesActual_NoDebeMesAnterior()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2026, 12, 3), new DateTime(2026, 12, 2), false, false)
                .Should().BeNull();
        }

        [Fact]
        public void Enero_MesAnteriorEsDiciembreDelAnioPrevio()
        {
            DeudaHelper.MesMasViejoAdeudado(new DateTime(2027, 1, 5), AltaVieja, false, false)
                .Should().Be((12, 2026));
        }
    }
}
