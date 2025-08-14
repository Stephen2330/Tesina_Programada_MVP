using Soporte_averias.Models;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Web.Mvc;

namespace Soporte_averias.Models
{
	public class CasoTecnicoViewModel
	{
		public int TN_IdCaso { get; set; }
		public DateTime TD_FechaCreacion { get; set; }
		public DateTime? TD_FechaCierre { get; set; }

		public string TN_TipoCaso { get; set; }






		// Propiedad para la prioridad del caso
		public string PrioridadCaso { get; set; }

		// Información del cliente
		public int TN_IdCliente { get; set; }
		public string ClienteNombre { get; set; }
		public string ClienteCorreo { get; set; }
		public int? ClienteTelefono { get; set; }

		// Información de la municipalidad
		public int TN_IdMunicipalidad { get; set; }
		public string MunicipalidadNombre { get; set; }

		// Información de la descripción del caso
		public int TN_IdDescripcionCaso { get; set; }
		public string DescripcionCaso { get; set; }

		// Información de prioridad
		public int TN_IdPrioridadCaso { get; set; }
		public string PrioridadNombre { get; set; }

		// Información del estado del caso
		public int TN_IdEstadoCaso { get; set; }
		public string EstadoCaso { get; set; }

		// Información del usuario asignado
		public int TN_IdUsuario { get; set; }
		public string UsuarioNombre { get; set; }
		public string UsuarioApellido { get; set; }

		// Productos seleccionados
		public List<ProductoSeleccionadoViewModel> ProductosSeleccionados { get; set; } = new List<ProductoSeleccionadoViewModel>();

		// Comentarios
		public List<ComentarioViewModel> Comentarios { get; set; } = new List<ComentarioViewModel>();

		// Otros datos
		public decimal MontoManoObra { get; set; }

		public decimal MontoTotalServicio
		{
			get
			{
				decimal totalProductos = ProductosSeleccionados?.Sum(p => p.MontoTotal) ?? 0;
				return totalProductos + MontoManoObra;
			}
		}
	}

}