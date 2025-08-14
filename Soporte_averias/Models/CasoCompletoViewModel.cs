using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web.Mvc;

namespace Soporte_averias.Models
{
	public class CasoCompletoViewModel
	{
		// Propiedades del caso
		//ID caso
		public int TN_IdCaso { get; set; }

		//Fecha Creación y cierre
		public DateTime TD_FechaCreacion { get; set; }
		public DateTime? TD_FechaCierre { get; set; }

		//Tipo caso

		[Required(ErrorMessage = "Debe seleccionar un tipo de caso válido.")]
		public string TN_TipoCaso { get; set; }


		// Información del cliente

		//ID cliente
		[Required(ErrorMessage ="Debe seleccionar un cliente.")]
		public int TN_IdCliente { get; set; }
		public string ClienteNombre { get; set; }
		public string ClienteCorreo { get; set; }
		public int? ClienteTelefono { get; set; }
		public IEnumerable<SelectListItem> Clientes { get; set; }

		// Información de la municipalidad

		// ID de la municipalidad
		[Required(ErrorMessage = "Debe seleccionar una municipalidad.")]
		public int TN_IdMunicipalidad { get; set; }
		public string MunicipalidadNombre { get; set; }
		public IEnumerable<SelectListItem> Municipalidades { get; set; }

		// Información de la descripción del caso
		// ID de la descripción del caso
		[Required(ErrorMessage = "Debe seleccionar una descripción del caso.")]
		public int TN_IdDescripcionCaso { get; set; }
		public string DescripcionCaso { get; set; }
		public IEnumerable<SelectListItem> Descripciones { get; set; }

		// Información de prioridad
		// ID de la prioridad
		[Required(ErrorMessage = "Debe seleccionar una prioridad.")]
		public int TN_IdPrioridadCaso { get; set; }
		public string PrioridadNombre { get; set; }
		public IEnumerable<SelectListItem> Prioridades { get; set; }

		// Información del estado del caso
		// ID del estado
		[Required(ErrorMessage = "Debe seleccionar un estado.")]
		public int TN_IdEstadoCaso { get; set; }
		public string EstadoCaso { get; set; }
		public IEnumerable<SelectListItem> Estados { get; set; }

		// Información del usuario asignado
		// ID del usuario asignado
		[Required(ErrorMessage = "Debe seleccionar un usuario.")]
		public int TN_IdUsuario { get; set; }
		public string UsuarioNombre { get; set; }
		public string UsuarioApellido { get; set; }
		public IEnumerable<SelectListItem> Usuarios { get; set; }

		// Productos seleccionados


		public List<SelectListItem> ProductosDisponibles { get; set; } = new List<SelectListItem>();


		[Required(ErrorMessage = "Debe seleccionar al menos un producto.")]
		public List<ProductoSeleccionadoViewModel> ProductosSeleccionados { get; set; } = new List<ProductoSeleccionadoViewModel>();


		// Otros datos
		[Required(ErrorMessage ="Debe agregar el monto de mano de obra")]
		public decimal MontoManoObra { get; set; }

		// Nuevo: Total del servicio (productos + mano de obra)
		public decimal MontoTotalServicio
		{
			get
			{
				// Calcula el total del servicio sumando los montos de los productos y la mano de obra
				decimal totalProductos = ProductosSeleccionados?.Sum(p => p.MontoTotal) ?? 0;
				return totalProductos + MontoManoObra;
			}
		}

		// Propiedades de comentarios
		public List<ComentarioViewModel> Comentarios { get; set; } = new List<ComentarioViewModel>();

		// Propiedad para agregar un nuevo comentario
		public string NuevoComentario { get; set; }
	}
}
