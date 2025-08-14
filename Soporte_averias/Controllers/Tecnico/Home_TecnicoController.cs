using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace Soporte_averias.Controllers.Tecnico
{
    public class Home_TecnicoController : Controller
    {
		// GET: Home_Tecnico
		public ActionResult Index()
		{
			return View();
		}

		public ActionResult About()
		{
			ViewBag.Title = "Sobre nosotros";
			return View();
		}

		public ActionResult Contact()
		{
			ViewBag.Message = "Estamos esperando su contacto.";
			ViewBag.Title = "Contacto";

			return View();
		}

		public ActionResult Cerrar_Sesion()
		{
			FormsAuthentication.SignOut();
			Session.Clear();

			return RedirectToAction("Inicio_Sesion", "Acceso");
		}
	}
}