using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Soporte_averias.Models
{
	public class ComentarioViewModel
	{
		public int CasoId { get; set; }
		public int ComentarioId { get; set; }
		public int UsuarioId { get; set; }
		public string Usuario { get; set; }
		public string UsuarioApellido { get; set; }
		public string Comentario { get; set; }

		public DateTime Fecha { get; set; }


	}
}