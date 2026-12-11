using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Seguridad;
using Tests.Fakes;

namespace Tests
{
    [TestClass]
    public class CorreccionesPromocionesTests
    {
        [TestInitialize] public void Setup()   => SessionManager.Logout();
        [TestCleanup]    public void Cleanup() => SessionManager.Logout();

        private static void LoginComo(int idUsuario)
        {
            SessionManager.Logout();
            SessionManager.Login(new BE.Usuario
            {
                Id = idUsuario,
                Username = "usuario" + idUsuario,
                Perfil = "Administrador",
                Contraseña = Encriptador.Hash("Admin1!")
            });
        }

        private static BE.PlanSuscripcion PlanActivo() => new BE.PlanSuscripcion
        {
            IdPlan = 1,
            Nombre = "Básico",
            LimitePrendas = 3,
            Precio = 1000,
            Estado = true
        };

        private class Contexto
        {
            public FakePromocionDAL DalPromocion = new FakePromocionDAL();
            public FakeSugerenciaPromocionDAL DalSugerencia = new FakeSugerenciaPromocionDAL();
            public FakePlanSuscripcionDAL DalPlan = new FakePlanSuscripcionDAL { PlanPorId = PlanActivo() };

            public BLL.Promocion CrearPromocion()
                => new BLL.Promocion(DalPromocion, DalSugerencia, DalPlan, idPlan => 0);

            public BLL.SugerenciaPromocion CrearSugerencia()
                => new BLL.SugerenciaPromocion(DalSugerencia, DalPlan);
        }

        private static BE.Promocion Promo(BE.EstadoPromocion estado) => new BE.Promocion
        {
            IdPromocion = 42,
            Nombre = "Promo Test",
            TipoDescuento = BE.TipoDescuento.Porcentaje,
            Valor = 10,
            FechaInicio = DateTime.Today.AddDays(-5),
            FechaFin = DateTime.Today.AddDays(30),
            Estado = estado,
            IdPlan = 1,
            IdUsuarioAlta = 1
        };

        private static BE.SugerenciaPromocion SugerenciaPendiente() => new BE.SugerenciaPromocion
        {
            IdSugerencia = 5, IdPlan = 1, Motivo = "m", TipoDescuentoSugerido = BE.TipoDescuento.Porcentaje,
            BeneficioEstimado = 100m, Estado = BE.EstadoSugerencia.Pendiente
        };

        private static Contexto ConSolicitudPendiente(out BE.Promocion promo)
        {
            var ctx = new Contexto();
            promo = Promo(BE.EstadoPromocion.Vigente);
            promo.MotivoBaja = "Erosiona el margen";
            ctx.DalPromocion.Todas.Add(promo);
            ctx.DalPromocion.Solicitudes.Add(new BE.SolicitudBajaPromocion
            {
                IdSolicitud = 1, IdPromocion = 42, IdUsuarioSolicita = 3, Motivo = "Erosiona el margen",
                Estado = BE.EstadoSolicitudBaja.Pendiente
            });
            return ctx;
        }

        private static void EsperarError(Action accion, string claveEsperada, int largoMaximo)
        {
            try { accion(); Assert.Fail("Debía lanzar " + claveEsperada); }
            catch (BE.AppException ex)
            {
                Assert.AreEqual(claveEsperada, ex.Clave);
                Assert.AreEqual(largoMaximo, (int)ex.Args[0], "El mensaje informa el largo máximo.");
                StringAssert.Contains(ex.Message, largoMaximo.ToString());
            }
        }

        private static string Texto(int largo) => new string('m', largo);

        [TestMethod]
        public void ValorInicialPromocion_LosTresTipos_DescuentanEl10PorCientoDelPrecioDelPlan()
        {
            var tipos = new[] { BE.TipoDescuento.Porcentaje, BE.TipoDescuento.MontoFijo, BE.TipoDescuento.PrecioPromocional };
            foreach (var precio in new[] { 1000m, 8000m, 1234.56m })
                foreach (var tipo in tipos)
                {
                    var sugerencia = SugerenciaPendiente();
                    sugerencia.TipoDescuentoSugerido = tipo;
                    var promocion = new BE.Promocion { TipoDescuento = tipo, Valor = sugerencia.ValorInicialPromocion(precio) };

                    decimal descuento = BLL.Politicas.PoliticaDescuento.DescuentoDe(promocion, precio);

                    Assert.AreEqual(Math.Round(precio * 10m / 100m, 2, MidpointRounding.AwayFromZero), descuento,
                        $"{tipo} sobre un plan de {precio}: el descuento inicial es el 10 % del precio.");
                }
        }

        [TestMethod]
        public void ValorInicialPromocion_PrecioPromocional_EsElNoventaPorCientoDelPrecio()
        {
            var sugerencia = SugerenciaPendiente();
            sugerencia.TipoDescuentoSugerido = BE.TipoDescuento.PrecioPromocional;

            Assert.AreEqual(7200m, sugerencia.ValorInicialPromocion(8000m), "Precio promocional = precio − 10 %, no el 10 % del precio.");
            Assert.AreEqual(1111.10m, sugerencia.ValorInicialPromocion(1234.56m));
            Assert.AreEqual(0m, sugerencia.ValorInicialPromocion(null), "Sin precio del plan no propone valor.");
            Assert.AreEqual(0m, sugerencia.ValorInicialPromocion(0m));
        }

        private static string SoloClave(string clave, string fallback, object[] args) => clave;

        private static string Formatear(string clave, string fallback, object[] args) =>
            args != null && args.Length > 0 ? string.Format(fallback, args) : fallback;

        private static BE.AnalisisImpactoPromocion Analisis(int? idSugerenciaOrigen, decimal? beneficioSugerencia, decimal? precioPlan)
        {
            var promocion = Promo(BE.EstadoPromocion.EnRevisionContable);
            promocion.IdSugerenciaOrigen = idSugerenciaOrigen;
            return new BE.AnalisisImpactoPromocion
            {
                Promocion = promocion,
                BeneficioEstimadoSugerencia = beneficioSugerencia,
                PrecioPlan = precioPlan,
                DescuentoPorCliente = precioPlan.HasValue ? 100m : 0m,
                ClientesActivosPlan = 3
            };
        }

        [TestMethod]
        public void TextoBeneficioGerencia_ConSugerencia_MuestraElBeneficioDeGerencia()
        {
            var a = Analisis(15, 300m, 1000m);
            Assert.AreEqual("promo.analisis.beneficio", GUI.PromocionesContabilidadForm.TextoBeneficioGerencia(a, SoloClave));
            StringAssert.Contains(GUI.PromocionesContabilidadForm.TextoBeneficioGerencia(a, Formatear), "#15");
        }

        [TestMethod]
        public void TextoBeneficioGerencia_AltaManual_DiceQueEsAltaManual()
        {
            var a = Analisis(null, null, 1000m);
            Assert.AreEqual("promo.analisis.sinsugerencia", GUI.PromocionesContabilidadForm.TextoBeneficioGerencia(a, SoloClave));
        }

        [TestMethod]
        public void TextoBeneficioGerencia_SugerenciaOrigenPerdida_DiceQueLaSugerenciaYaNoExiste()
        {
            var a = Analisis(15, null, 1000m);
            Assert.IsTrue(a.SugerenciaOrigenPerdida);

            Assert.AreEqual("promo.analisis.sugerenciaperdida", GUI.PromocionesContabilidadForm.TextoBeneficioGerencia(a, SoloClave));
            string texto = GUI.PromocionesContabilidadForm.TextoBeneficioGerencia(a, Formatear);
            StringAssert.Contains(texto, "#15");
            Assert.IsFalse(texto.Contains("Alta manual"), "No es un alta manual: la promoción salió de una sugerencia.");
        }

        [TestMethod]
        public void MotivosMargenNoCalculable_PlanInexistente_DiceQueElPlanYaNoExiste()
        {
            var motivos = GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(Analisis(null, null, null), SoloClave);
            CollectionAssert.AreEqual(new[] { "promo.analisis.calc.sinplan" }, motivos);
        }

        [TestMethod]
        public void MotivosMargenNoCalculable_SugerenciaOrigenPerdida_DiceQueLaSugerenciaYaNoExiste()
        {
            var a = Analisis(15, null, 1000m);
            Assert.IsFalse(a.MargenCalculable);

            CollectionAssert.AreEqual(new[] { "promo.analisis.calc.sugerenciaperdida" },
                GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(a, SoloClave));
            string texto = GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(a, Formatear).Single();
            StringAssert.Contains(texto, "#15");
            Assert.IsFalse(texto.Contains("el plan de la promoción ya no existe"), "El plan existe: lo que falta es la sugerencia.");
        }

        [TestMethod]
        public void MotivosMargenNoCalculable_SinPlanNiSugerencia_DaLosDosMotivos()
        {
            CollectionAssert.AreEqual(new[] { "promo.analisis.calc.sinplan", "promo.analisis.calc.sugerenciaperdida" },
                GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(Analisis(15, null, null), SoloClave));
        }

        [TestMethod]
        public void MotivosMargenNoCalculable_MargenCalculable_NoDaMotivos()
        {
            Assert.AreEqual(0, GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(Analisis(15, 300m, 1000m), SoloClave).Count);
            Assert.AreEqual(0, GUI.PromocionesContabilidadForm.MotivosMargenNoCalculable(Analisis(null, null, 1000m), SoloClave).Count);
        }

        [TestMethod]
        public void RegistrarSugerencia_MotivoDeMasDe500Caracteres_SeRechaza()
        {
            LoginComo(1);
            var ctx = new Contexto();

            EsperarError(() => ctx.CrearSugerencia().RegistrarSugerencia("Test", BE.OrigenMetrica.Manual, 1, Texto(501),
                BE.TipoDescuento.Porcentaje, 1000m, 30m), "err.bll.sugerenciapromocion.motivo_largo", 500);
            Assert.AreEqual(0, ctx.DalSugerencia.AltaVeces);
        }

        [TestMethod]
        public void RegistrarSugerencia_MotivoDe500Caracteres_SeAcepta()
        {
            LoginComo(1);
            var ctx = new Contexto();

            ctx.CrearSugerencia().RegistrarSugerencia("Test", BE.OrigenMetrica.Manual, 1, "  " + Texto(500) + "  ",
                BE.TipoDescuento.Porcentaje, 1000m, 30m);

            Assert.AreEqual(1, ctx.DalSugerencia.AltaVeces);
            Assert.AreEqual(500, ctx.DalSugerencia.UltimoAlta.Motivo.Length);
            Assert.AreEqual(500, BLL.SugerenciaPromocion.LargoMaximoMotivo);
        }

        [TestMethod]
        public void DescartarSugerencia_MotivoDeMasDe500Caracteres_SeRechaza()
        {
            LoginComo(1);
            var ctx = new Contexto();
            ctx.DalSugerencia.SugerenciaPorId = SugerenciaPendiente();

            EsperarError(() => ctx.CrearSugerencia().DescartarSugerencia("Test", 5, Texto(501)),
                "err.bll.sugerenciapromocion.motivodescarte_largo", 500);
            Assert.AreEqual(0, ctx.DalSugerencia.DescartarVeces);
        }

        [TestMethod]
        public void DescartarSugerencia_MotivoDe500Caracteres_SeAcepta()
        {
            LoginComo(1);
            var ctx = new Contexto();
            ctx.DalSugerencia.SugerenciaPorId = SugerenciaPendiente();

            ctx.CrearSugerencia().DescartarSugerencia("Test", 5, Texto(500));

            Assert.AreEqual(1, ctx.DalSugerencia.DescartarVeces);
            Assert.AreEqual(500, ctx.DalSugerencia.UltimoMotivoDescarte.Length);
        }

        [TestMethod]
        public void DarDeBaja_MotivoDeMasDe500Caracteres_SeRechaza()
        {
            LoginComo(1);
            var ctx = new Contexto();
            var promo = Promo(BE.EstadoPromocion.Vigente);
            ctx.DalPromocion.Todas.Add(promo);

            EsperarError(() => ctx.CrearPromocion().DarDeBaja("Test", promo, Texto(501)),
                "err.bll.promocion.motivobaja_admin_largo", 500);
            Assert.AreEqual(BE.EstadoPromocion.Vigente, promo.Estado);
            Assert.AreEqual(0, ctx.DalPromocion.DarDeBajaVeces);
        }

        [TestMethod]
        public void DarDeBaja_MotivoDe500Caracteres_SeAcepta()
        {
            LoginComo(1);
            var ctx = new Contexto();
            var promo = Promo(BE.EstadoPromocion.Vigente);
            ctx.DalPromocion.Todas.Add(promo);

            ctx.CrearPromocion().DarDeBaja("Test", promo, Texto(500));

            Assert.AreEqual(BE.EstadoPromocion.DadaDeBaja, promo.Estado);
            Assert.AreEqual(500, ctx.DalPromocion.Historial[0].Observacion.Length);
            Assert.AreEqual(500, BLL.Promocion.LargoMaximoMotivo);
        }

        [TestMethod]
        public void SolicitarBaja_MotivoDeMasDe500Caracteres_SeRechaza()
        {
            LoginComo(3);
            var ctx = new Contexto();
            var promo = Promo(BE.EstadoPromocion.Vigente);
            ctx.DalPromocion.Todas.Add(promo);

            EsperarError(() => ctx.CrearPromocion().SolicitarBaja("Test", promo, Texto(501)),
                "err.bll.promocion.motivobaja_largo", 500);
            Assert.AreEqual(0, ctx.DalPromocion.Solicitudes.Count);
        }

        [TestMethod]
        public void SolicitarBaja_MotivoDe500Caracteres_SeAcepta()
        {
            LoginComo(3);
            var ctx = new Contexto();
            var promo = Promo(BE.EstadoPromocion.Vigente);
            ctx.DalPromocion.Todas.Add(promo);

            ctx.CrearPromocion().SolicitarBaja("Test", promo, Texto(500));

            Assert.AreEqual(1, ctx.DalPromocion.Solicitudes.Count);
            Assert.AreEqual(500, ctx.DalPromocion.Solicitudes[0].Motivo.Length);
        }

        [TestMethod]
        public void AtenderSolicitud_SigueVigente_RespuestaDeMasDe500Caracteres_SeRechaza()
        {
            LoginComo(1);
            var ctx = ConSolicitudPendiente(out _);
            var solicitud = ctx.DalPromocion.Solicitudes[0];

            EsperarError(() => ctx.CrearPromocion().AtenderSolicitud("Test", solicitud, Texto(501), darDeBaja: false),
                "err.bll.promocion.respuesta_larga", 500);
            Assert.IsTrue(solicitud.EstaPendiente());
            Assert.IsNull(ctx.DalPromocion.UltimaResolucion);
        }

        [TestMethod]
        public void AtenderSolicitud_SigueVigente_RespuestaDe500Caracteres_SeAcepta()
        {
            LoginComo(1);
            var ctx = ConSolicitudPendiente(out var promo);
            var solicitud = ctx.DalPromocion.Solicitudes[0];

            ctx.CrearPromocion().AtenderSolicitud("Test", solicitud, Texto(500), darDeBaja: false);

            Assert.AreEqual(500, ctx.DalPromocion.UltimaResolucion.Respuesta.Length);
            Assert.AreEqual(BE.EstadoPromocion.Vigente, promo.Estado);
        }

        [TestMethod]
        public void AtenderSolicitud_DarDeBaja_ElLimiteDejaLugarAlPrefijoDelHistorial()
        {
            int largoPrefijo = "Solicitud de baja #1 atendida: ".Length;
            Assert.AreEqual(500 - largoPrefijo, BLL.Promocion.LargoMaximoRespuesta(1, darDeBaja: true));
            Assert.AreEqual(500, BLL.Promocion.LargoMaximoRespuesta(1, darDeBaja: false));
        }

        [TestMethod]
        public void AtenderSolicitud_DarDeBaja_RespuestaUnCaracterSobreElLimite_SeRechaza()
        {
            LoginComo(1);
            var ctx = ConSolicitudPendiente(out var promo);
            var solicitud = ctx.DalPromocion.Solicitudes[0];
            int limite = BLL.Promocion.LargoMaximoRespuesta(1, darDeBaja: true);

            EsperarError(() => ctx.CrearPromocion().AtenderSolicitud("Test", solicitud, Texto(limite + 1), darDeBaja: true),
                "err.bll.promocion.respuesta_larga", limite);
            Assert.AreEqual(BE.EstadoPromocion.Vigente, promo.Estado);
            Assert.IsTrue(solicitud.EstaPendiente());
            Assert.AreEqual(0, ctx.DalPromocion.Transiciones);
        }

        [TestMethod]
        public void AtenderSolicitud_DarDeBaja_RespuestaEnElLimite_SeAceptaYElHistorialEntraEnLaColumna()
        {
            LoginComo(1);
            var ctx = ConSolicitudPendiente(out var promo);
            var solicitud = ctx.DalPromocion.Solicitudes[0];
            int limite = BLL.Promocion.LargoMaximoRespuesta(1, darDeBaja: true);

            ctx.CrearPromocion().AtenderSolicitud("Test", solicitud, Texto(limite), darDeBaja: true);

            Assert.AreEqual(BE.EstadoPromocion.DadaDeBaja, promo.Estado);
            Assert.AreEqual(500, ctx.DalPromocion.Historial[0].Observacion.Length, "PromocionHistorial.Observacion es NVARCHAR(500).");
            Assert.AreEqual(limite, ctx.DalPromocion.Solicitudes[0].Respuesta.Length);
        }
    }
}
