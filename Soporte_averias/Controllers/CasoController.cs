//Caso Controller Administrador

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Mvc;
using iTextSharp.text.pdf;
using iTextSharp.text;
using PagedList;
using Soporte_averias.Models;
using Soporte_averias.Permissions;
using OfficeOpenXml.Style;
using OfficeOpenXml;
using System.Diagnostics;

namespace Soporte_averias.Controllers
{
	[ValidarSesionAttribute]
	[PermisosRol(Rol.Administrador)]
	public class CasoController : Controller
	{
		private SOPORTEEntities3 db = new SOPORTEEntities3();

		// GET: Caso/Index
		public ActionResult Index(int? page, int? selectEstado)
		{
			ViewBag.Title = "Lista de casos";
			ConfigureSelectListForEstado();

			ViewBag.selectEstado = selectEstado;

			int pageSize = 10;
			int pageNumber = page ?? 1;

			// Cargar datos desde la base de datos
			var casosQuery = db.TBL_Caso
				.Include(c => c.TBL_Cliente)
				.Include(c => c.TBL_DescripcionCaso)
				.Include(c => c.TBL_EstadoCaso)
				.Include(c => c.TBL_Municipalidad)
				.Include(c => c.TBL_PrioridadCaso)
				.Include(c => c.TBL_Usuario)
				.Include(c => c.TBL_DetalleProductoCaso.Select(p => p.TBL_Producto));

			// Aplicar el filtro por estado si selectEstado tiene un valor
			if (selectEstado.HasValue)
			{
				casosQuery = casosQuery.Where(c => c.TN_IdEstadoCaso == selectEstado.Value);
			}

			// Cargar datos en memoria
			var casosList = casosQuery.ToList();

			// Proyectar los resultados al ViewModel
			var casos = casosList
				.Select(c => new CasoCompletoViewModel
				{
					TN_IdCaso = c.TN_IdCaso,
					TD_FechaCreacion = c.TD_FechaCreacion ?? DateTime.MinValue,
					TD_FechaCierre = c.TD_FechaCierre,
					UsuarioNombre = c.TBL_Usuario.TC_Nombre,
					UsuarioApellido = c.TBL_Usuario.TC_PrimerApellido,
					ClienteNombre = c.TBL_Cliente.TC_Nombre,
					ClienteCorreo = c.TBL_Cliente.TC_Correo,
					ClienteTelefono = c.TBL_Cliente.TN_Telefono,
					MunicipalidadNombre = c.TBL_Municipalidad.TC_Nombre,
					DescripcionCaso = c.TBL_DescripcionCaso.TC_Descripcion,
					PrioridadNombre = c.TBL_PrioridadCaso.TC_Nombre,
					EstadoCaso = c.TBL_EstadoCaso.TC_Nombre,
					TN_TipoCaso = c.TN_TipoCaso,
					MontoManoObra = c.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0,
					ProductosSeleccionados = c.TBL_DetalleProductoCaso.Select(p => new ProductoSeleccionadoViewModel
					{
						IdProducto = p.TN_IdProducto,
						NombreProducto = p.TBL_Producto.TC_Nombre,
						Cantidad = p.TN_Cantidad,
						PrecioUnitario = p.TBL_Producto.TN_Precio_Unitario ?? 0
					}).ToList(),
				})
				.OrderBy(c => c.ClienteNombre)
				.ToPagedList(pageNumber, pageSize);

			ViewBag.TotalPages = casos.PageCount;
			ViewBag.PageNumber = casos.PageNumber;

			return View(casos);
		}


		// GET: Caso/Create
		public ActionResult Create()
		{

			var model = PrepareCasoCompletoViewModel();
			return View(model);
		}

		// Método para normalizar cadenas (quitar acentos y convertir a minúsculas)
		private string NormalizeString(string input)
		{
			return string.Concat(input.Normalize(NormalizationForm.FormD)
									  .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
						 .Normalize(NormalizationForm.FormC)
						 .ToLower();
		}

		// POST: Caso/Create
		[HttpPost]
		[ValidateAntiForgeryToken]
		public ActionResult Create(CasoCompletoViewModel model)
		{

			if (model.ProductosSeleccionados == null || !model.ProductosSeleccionados.Any())
{
    ModelState.AddModelError("", "Debe seleccionar al menos un producto.");
    return View(model);
}



			foreach (var producto in model.ProductosSeleccionados)
			{
				if (string.IsNullOrEmpty(producto.IdProducto.ToString()) || producto.IdProducto <= 0)
				{
					ModelState.AddModelError("", "Debe seleccionar un producto válido.");
					break;
				}
			}


			// Validar que cada producto tenga una cantidad mayor a 0
			foreach (var producto in model.ProductosSeleccionados)
			{
				if (producto.Cantidad <= 0)
				{
					ModelState.AddModelError("", $"La cantidad del producto {producto.NombreProducto} debe ser mayor a 0.");
				}
			}


			// Validar que el MontoManoObra sea un número válido
			if (!decimal.TryParse(model.MontoManoObra.ToString(), out decimal montoValido) || montoValido <= 0)
			{
				ModelState.AddModelError(nameof(model.MontoManoObra), "El monto de mano de obra debe ser un número positivo.");
			}


			// Validar listas desplegables
			if (model.TN_IdMunicipalidad <= 0)
			{
				ModelState.AddModelError("TN_IdMunicipalidad", "Debe seleccionar una municipalidad válida.");
			}

			if (model.TN_IdCliente <= 0)
			{
				ModelState.AddModelError("TN_IdCliente", "Debe seleccionar un cliente válido.");
			}

			if (model.TN_IdDescripcionCaso <= 0)
			{
				ModelState.AddModelError("TN_IdDescripcionCaso", "Debe seleccionar una descripción válida.");
			}

			if (model.TN_IdPrioridadCaso <= 0)
			{
				ModelState.AddModelError("TN_IdPrioridadCaso", "Debe seleccionar una prioridad válida.");
			}

			if (model.TN_IdEstadoCaso <= 0)
			{
				ModelState.AddModelError("TN_IdEstadoCaso", "Debe seleccionar un estado válido.");
			}

			// Verificar si el ModelState tiene errores antes de continuar
			if (!ModelState.IsValid)
			{
				// Recargar las listas desplegables
				model = PrepareCasoCompletoViewModel(model);
				return View(model);
			}





			// Obtener IDs de productos seleccionados
			var productIds = model.ProductosSeleccionados.Select(p => p.IdProducto).ToList();



			var tipoCaso = model.TN_TipoCaso?.ToLower();
			if (tipoCaso == "instalación" || tipoCaso == "cambio")
			{
				// Consultar productos de la base de datos de una vez
				var productosEnBase = db.TBL_Producto.Where(p => productIds.Contains(p.TN_IdProducto)).ToList();


				foreach (var producto in model.ProductosSeleccionados)
				{
					var productoEnBase = productosEnBase.FirstOrDefault(p => p.TN_IdProducto == producto.IdProducto);
					if (productoEnBase == null)
					{
						ModelState.AddModelError("", $"El producto con ID {producto.IdProducto} no existe.");
						return View(model);
					}

					if (producto.Cantidad > productoEnBase.TN_Cantidad_Inventario)
					{
						ModelState.AddModelError("", $"La cantidad solicitada para '{productoEnBase.TC_Nombre}' ({producto.Cantidad}) excede el inventario disponible ({productoEnBase.TN_Cantidad_Inventario}).");
						return View(model);
					}
				}
			}

			// Crear y guardar el caso
			var caso = new TBL_Caso
			{
				TN_IdCliente = model.TN_IdCliente,
				TN_IdMunicipalidad = model.TN_IdMunicipalidad,
				TN_IdDescripcionCaso = model.TN_IdDescripcionCaso,
				TN_IdPrioridadCaso = model.TN_IdPrioridadCaso,
				TN_IdEstadoCaso = model.TN_IdEstadoCaso,
				TN_IdUsuario = model.TN_IdUsuario,
				TN_TipoCaso = model.TN_TipoCaso,
				TD_FechaCreacion = DateTime.Now
			};

			db.TBL_Caso.Add(caso);
			db.SaveChanges();


			foreach (var producto in model.ProductosSeleccionados)
			{
				var detalle = new TBL_DetalleProductoCaso
				{
					TN_IdCaso = caso.TN_IdCaso,
					TN_IdProducto = producto.IdProducto,
					TN_Cantidad = producto.Cantidad,
					TN_MontoManoObra = model.MontoManoObra
				};

				foreach (var producto2 in model.ProductosSeleccionados)
				{
					Debug.WriteLine($"Producto ID: {producto2.IdProducto}, Cantidad: {producto2.Cantidad}");
				}



				db.TBL_DetalleProductoCaso.Add(detalle);
			}

			try
			{
				db.SaveChanges();
			}
			catch (System.Data.Entity.Validation.DbEntityValidationException ex)
			{
				foreach (var validationErrors in ex.EntityValidationErrors)
				{
					foreach (var validationError in validationErrors.ValidationErrors)
					{
						Debug.WriteLine($"Property: {validationError.PropertyName} Error: {validationError.ErrorMessage}");
					}
				}

				// Puedes agregar un mensaje de error para mostrar al usuario o redirigirlo a otra vista
				ModelState.AddModelError("", "Ocurrió un error al guardar los datos. Revisa las validaciones.");
				return View(model);
			}

			// Agregar productos al caso


			return RedirectToAction("Index");
		}



		// GET: Caso/Edit/5
		public ActionResult Edit(int? id)
		{
			if (id == null)
			{
				return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
			}

			// Cargar el caso con todas las relaciones necesarias
			var caso = db.TBL_Caso
				.Include(c => c.TBL_DetalleProductoCaso.Select(d => d.TBL_Producto))
				.Include(c => c.TBL_Cliente)
				.Include(c => c.TBL_Usuario)
				.Include(c => c.TBL_Municipalidad)
				.Include(c => c.TBL_DescripcionCaso)
				.Include(c => c.TBL_PrioridadCaso)
				.Include(c => c.TBL_EstadoCaso)
				.FirstOrDefault(c => c.TN_IdCaso == id);

			if (caso == null)
			{
				return HttpNotFound();
			}

			// Crear el ViewModel
			var model = PrepareCasoCompletoViewModel();

			// Configurar propiedades específicas del caso seleccionado
			model.TN_IdCaso = caso.TN_IdCaso;
			model.TN_IdCliente = caso.TN_IdCliente ?? 0; // Aseguramos que no sea null
			model.TN_IdMunicipalidad = caso.TN_IdMunicipalidad ?? 0;
			model.TN_IdDescripcionCaso = caso.TN_IdDescripcionCaso ?? 0;
			model.TN_IdPrioridadCaso = caso.TN_IdPrioridadCaso ?? 0;
			model.TN_IdEstadoCaso = caso.TN_IdEstadoCaso ?? 0;
			model.TN_IdUsuario = caso.TN_IdUsuario ?? 0;
			model.TN_TipoCaso = caso.TN_TipoCaso;
			model.MontoManoObra = caso.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0;

			// Cargar productos seleccionados
			model.ProductosSeleccionados = caso.TBL_DetalleProductoCaso.Select(p => new ProductoSeleccionadoViewModel
			{
				IdProducto = p.TN_IdProducto,
				NombreProducto = p.TBL_Producto?.TC_Nombre,
				Cantidad = p.TN_Cantidad,
				PrecioUnitario = p.TBL_Producto?.TN_Precio_Unitario ?? 0
			}).ToList();

			// Configurar nombres adicionales
			model.ClienteNombre = caso.TBL_Cliente?.TC_Nombre;
			model.ClienteCorreo = caso.TBL_Cliente?.TC_Correo;
			model.ClienteTelefono = caso.TBL_Cliente?.TN_Telefono;
			model.UsuarioNombre = caso.TBL_Usuario?.TC_Nombre;
			model.UsuarioApellido = caso.TBL_Usuario?.TC_PrimerApellido;
			model.MunicipalidadNombre = caso.TBL_Municipalidad?.TC_Nombre;
			model.DescripcionCaso = caso.TBL_DescripcionCaso?.TC_Descripcion;
			model.PrioridadNombre = caso.TBL_PrioridadCaso?.TC_Nombre;
			model.EstadoCaso = caso.TBL_EstadoCaso?.TC_Nombre;

			return View(model);
		}


		// POST: Caso/Edit/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public ActionResult Edit(CasoCompletoViewModel model)
		{
			// Validar MontoManoObra
			if (!decimal.TryParse(model.MontoManoObra.ToString(), out decimal montoManoObra) || montoManoObra < 0)
			{
				ModelState.AddModelError(nameof(model.MontoManoObra), "El monto de mano de obra debe ser un número positivo.");
			}

			// Validar que haya al menos un producto seleccionado
			if (model.ProductosSeleccionados == null || !model.ProductosSeleccionados.Any())
			{
				ModelState.AddModelError(nameof(model.ProductosSeleccionados), "Debe mantener al menos un producto en el caso.");
			}

			// Validar cada producto seleccionado
			foreach (var producto in model.ProductosSeleccionados)
			{
				if (producto.IdProducto <= 0)
				{
					ModelState.AddModelError(nameof(producto.IdProducto), "Debe seleccionar un producto válido.");
				}

				if (producto.Cantidad <= 0)
				{
					ModelState.AddModelError("", $"La cantidad del producto {producto.NombreProducto} debe ser mayor a 0.");
				}
			}

			// Si el modelo no es válido, regresar a la vista con los errores
			if (!ModelState.IsValid)
			{

				model = PrepareCasoCompletoViewModel(model); // Recargar listas desplegables y datos faltantes
				return View(model); // Regresa la vista con los errores
			}



			// Obtener el caso original
			var casoOriginal = db.TBL_Caso
				.Include(c => c.TBL_DetalleProductoCaso)
				.FirstOrDefault(c => c.TN_IdCaso == model.TN_IdCaso);

			if (casoOriginal == null)
			{
				return HttpNotFound();
			}


			// Verificar cambios en el tipo de caso
			if (casoOriginal.TN_TipoCaso?.ToLower() != model.TN_TipoCaso?.ToLower())
			{
				var tipoCasoAnterior = casoOriginal.TN_TipoCaso?.ToLower();
				var tipoCasoNuevo = model.TN_TipoCaso?.ToLower();

				if ((tipoCasoAnterior == "revisión" || tipoCasoAnterior == "mantenimiento") &&
					(tipoCasoNuevo == "instalación" || tipoCasoNuevo == "cambio"))
				{
					// Rebajar stock
					foreach (var producto in model.ProductosSeleccionados)
					{
						var productoEnBase = db.TBL_Producto.FirstOrDefault(p => p.TN_IdProducto == producto.IdProducto);
						if (productoEnBase != null && productoEnBase.TN_Cantidad_Inventario >= producto.Cantidad)
						{
							productoEnBase.TN_Cantidad_Inventario -= producto.Cantidad;
						}
					}
				}
				else if ((tipoCasoAnterior == "instalación" || tipoCasoAnterior == "cambio") &&
						 (tipoCasoNuevo == "revisión" || tipoCasoNuevo == "mantenimiento"))
				{
					// Restaurar stock
					foreach (var producto in casoOriginal.TBL_DetalleProductoCaso)
					{
						var productoEnBase = db.TBL_Producto.FirstOrDefault(p => p.TN_IdProducto == producto.TN_IdProducto);
						if (productoEnBase != null)
						{
							productoEnBase.TN_Cantidad_Inventario += producto.TN_Cantidad;
						}
					}
				}
			}


			// Actualizar los campos principales del caso
			// Actualizar el caso
			casoOriginal.TN_IdCliente = model.TN_IdCliente;
			casoOriginal.TN_IdMunicipalidad = model.TN_IdMunicipalidad;
			casoOriginal.TN_IdDescripcionCaso = model.TN_IdDescripcionCaso;
			casoOriginal.TN_IdPrioridadCaso = model.TN_IdPrioridadCaso;
			casoOriginal.TN_IdEstadoCaso = model.TN_IdEstadoCaso;
			casoOriginal.TN_IdUsuario = model.TN_IdUsuario;
			casoOriginal.TN_TipoCaso = model.TN_TipoCaso;


			// Verificar si el estado es "Cerrado" y establecer la fecha de cierre si corresponde
			var estadoCerrado = db.TBL_EstadoCaso.FirstOrDefault(e => e.TC_Nombre.Equals("Cerrados", StringComparison.OrdinalIgnoreCase));
			casoOriginal.TD_FechaCierre = estadoCerrado != null && casoOriginal.TN_IdEstadoCaso == estadoCerrado.TN_IdEstadoCaso
				? DateTime.Now
				: (DateTime?)null;

			// Manejo de productos seleccionados
			var productosEliminados = casoOriginal.TBL_DetalleProductoCaso
				.Where(dp => !model.ProductosSeleccionados.Any(mp => mp.IdProducto == dp.TN_IdProducto))
				.ToList();

			foreach (var productoEliminado in productosEliminados)
			{
				db.TBL_DetalleProductoCaso.Remove(productoEliminado);
			}

			foreach (var productoSeleccionado in model.ProductosSeleccionados)
			{
				var detalleExistente = casoOriginal.TBL_DetalleProductoCaso
					.FirstOrDefault(dp => dp.TN_IdProducto == productoSeleccionado.IdProducto);

				if (detalleExistente != null)
				{
					detalleExistente.TN_Cantidad = productoSeleccionado.Cantidad;
					detalleExistente.TN_MontoManoObra = model.MontoManoObra;
				}
				else
				{
					var nuevoDetalle = new TBL_DetalleProductoCaso
					{
						TN_IdCaso = casoOriginal.TN_IdCaso,
						TN_IdProducto = productoSeleccionado.IdProducto,
						TN_Cantidad = productoSeleccionado.Cantidad,
						TN_MontoManoObra = model.MontoManoObra
					};
					db.TBL_DetalleProductoCaso.Add(nuevoDetalle);
				}
			}



			try
			{
				db.Entry(casoOriginal).State = EntityState.Modified;

				// Guardar los cambios en la base de datos
				db.SaveChanges();
				TempData["SuccessMessage"] = "El caso se actualizó correctamente.";
				return RedirectToAction("Index"); // Redirigir al índice si todo fue bien
			}
			catch (Exception ex)
			{
				// Manejar posibles errores al guardar
				ModelState.AddModelError("", "Ocurrió un error al actualizar el caso. Por favor, inténtelo nuevamente.");
				Console.WriteLine($"Error al guardar: {ex.Message}");
				model = PrepareCasoCompletoViewModel(model); // Recargar listas desplegables y datos
				return View(model);
			}
		}


		private CasoCompletoViewModel PrepareCasoCompletoViewModel(TBL_Caso caso = null)
		{
			var clientes = db.TBL_Cliente.ToList(); // Cargar datos en memoria
			var municipalidades = db.TBL_Municipalidad.ToList();
			var descripciones = db.TBL_DescripcionCaso.ToList();
			var prioridades = db.TBL_PrioridadCaso.ToList();
			var estados = db.TBL_EstadoCaso.ToList();
			var usuarios = db.TBL_Usuario.ToList();
			var productos = db.TBL_Producto.Where(p => p.TN_Cantidad_Inventario > 0).ToList();

			var model = new CasoCompletoViewModel
			{
				Clientes = clientes.Select(c => new SelectListItem
				{
					Value = c.TN_IdCliente.ToString(),
					Text = c.TC_Nombre
				}).ToList(),

				Municipalidades = municipalidades.Select(m => new SelectListItem
				{
					Value = m.TN_IdMunicipalidad.ToString(),
					Text = m.TC_Nombre
				}).ToList(),

				Descripciones = descripciones.Select(d => new SelectListItem
				{
					Value = d.TN_IdDescripcionCaso.ToString(),
					Text = d.TC_Descripcion
				}).ToList(),

				Prioridades = prioridades.Select(p => new SelectListItem
				{
					Value = p.TN_IdPrioridadCaso.ToString(),
					Text = p.TC_Nombre
				}).ToList(),

				Estados = estados.Select(e => new SelectListItem
				{
					Value = e.TN_IdEstadoCaso.ToString(),
					Text = e.TC_Nombre
				}).ToList(),

				Usuarios = usuarios.Select(u => new SelectListItem
				{
					Value = u.TN_IdUsuario.ToString(),
					Text = $"{u.TC_Nombre} {u.TC_PrimerApellido}" // Concatenación segura en memoria
				}).ToList(),

				ProductosDisponibles = new List<SelectListItem>
{
	new SelectListItem { Value = "0", Text = "Seleccione un producto" }
}.Concat(productos.Select(p => new SelectListItem
{
	Value = p.TN_IdProducto.ToString(),
	Text = $"{p.TC_Nombre} (Stock: {p.TN_Cantidad_Inventario})"
})).ToList(),


				ProductosSeleccionados = caso?.TBL_DetalleProductoCaso.Select(p => new ProductoSeleccionadoViewModel
				{
					IdProducto = p.TN_IdProducto,
					NombreProducto = p.TBL_Producto?.TC_Nombre,
					Cantidad = p.TN_Cantidad,
					PrecioUnitario = p.TBL_Producto?.TN_Precio_Unitario ?? 0
				}).ToList() ?? new List<ProductoSeleccionadoViewModel>()
			};

			// Construir el diccionario de precios para JavaScript
			ViewBag.ProductPrices = productos.ToDictionary(p => p.TN_IdProducto.ToString(), p => p.TN_Precio_Unitario);

			return model;
		}
		private CasoCompletoViewModel PrepareCasoCompletoViewModel(CasoCompletoViewModel model)
		{
			model.Clientes = db.TBL_Cliente.Select(c => new SelectListItem
			{
				Value = c.TN_IdCliente.ToString(),
				Text = c.TC_Nombre
			}).ToList();

			model.Municipalidades = db.TBL_Municipalidad.Select(m => new SelectListItem
			{
				Value = m.TN_IdMunicipalidad.ToString(),
				Text = m.TC_Nombre
			}).ToList();

			model.Descripciones = db.TBL_DescripcionCaso.Select(d => new SelectListItem
			{
				Value = d.TN_IdDescripcionCaso.ToString(),
				Text = d.TC_Descripcion
			}).ToList();

			model.Prioridades = db.TBL_PrioridadCaso.Select(p => new SelectListItem
			{
				Value = p.TN_IdPrioridadCaso.ToString(),
				Text = p.TC_Nombre
			}).ToList();

			model.Estados = db.TBL_EstadoCaso.Select(e => new SelectListItem
			{
				Value = e.TN_IdEstadoCaso.ToString(),
				Text = e.TC_Nombre
			}).ToList();

			model.Usuarios = db.TBL_Usuario
	.ToList() // Carga los datos en memoria
	.Select(u => new SelectListItem
	{
		Value = u.TN_IdUsuario.ToString(),
		Text = $"{u.TC_Nombre} {u.TC_PrimerApellido}" // Ahora sí puedes usar interpolación
	}).ToList();


			model.ProductosDisponibles = new List<SelectListItem>
	{
		new SelectListItem { Value = "0", Text = "Seleccione un producto" }
	}.Concat(db.TBL_Producto
				.Where(p => p.TN_Cantidad_Inventario > 0)
				.ToList()
				.Select(p => new SelectListItem
				{
					Value = p.TN_IdProducto.ToString(),
					Text = $"{p.TC_Nombre} (Stock: {p.TN_Cantidad_Inventario})"
				})).ToList();

			return model;
		}

		private void ConfigureSelectListForEstado()
		{
			var estados = db.TBL_EstadoCaso.OrderBy(e => e.TC_Nombre).ToList();
			ViewBag.Estados = new SelectList(estados, "TN_IdEstadoCaso", "TC_Nombre");
		}

		public ActionResult ExportToPdf(string searchText, int? page)
		{
			var casos = db.TBL_Caso
						  .Include(c => c.TBL_Cliente)
						  .Include(c => c.TBL_Usuario)
						  .Include(c => c.TBL_Municipalidad)
						  .Include(c => c.TBL_DetalleProductoCaso.Select(p => p.TBL_Producto))
						  .AsQueryable();

			if (!string.IsNullOrEmpty(searchText))
			{
				casos = casos.Where(c => c.TBL_Cliente.TC_Nombre.Contains(searchText) ||
										 c.TBL_Municipalidad.TC_Nombre.Contains(searchText));
			}

			casos = casos.OrderBy(c => c.TD_FechaCreacion);
			var pagedCasos = casos.ToList();

			// Crear el documento PDF
			Document pdfDoc = new Document(PageSize.A4.Rotate(), 10f, 10f, 10f, 10f); // Orientación horizontal
			MemoryStream memoryStream = new MemoryStream();
			PdfWriter.GetInstance(pdfDoc, memoryStream);
			pdfDoc.Open();

			// Título
			pdfDoc.Add(new Paragraph("Reporte de casos", new Font(Font.FontFamily.HELVETICA, 14, Font.BOLD)));
			pdfDoc.Add(new Paragraph($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm:ss}\n\n"));

			// Crear tabla con 9 columnas
			PdfPTable pdfTable = new PdfPTable(9)
			{
				WidthPercentage = 100
			};

			// Definir los encabezados
			Font headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12);
			BaseColor headerBackgroundColor = new BaseColor(192, 192, 192);
			string[] headers = { "Fecha creación", "Empleado asignado", "Tipo caso", "Municipalidad", "Cliente", "Productos", "Estado", "Mano de obra (en colones)", "Total servicio (en colones)" };

			foreach (var header in headers)
			{
				PdfPCell headerCell = new PdfPCell(new Phrase(header, headerFont))
				{
					BackgroundColor = headerBackgroundColor,
					HorizontalAlignment = Element.ALIGN_CENTER
				};
				pdfTable.AddCell(headerCell);
			}

			// Agregar los datos
			foreach (var caso in pagedCasos)
			{
				// Fecha de creación
				pdfTable.AddCell(caso.TD_FechaCreacion.HasValue ? caso.TD_FechaCreacion.Value.ToString("dd/MM/yyyy") : "N/A");

				// Empleado asignado
				pdfTable.AddCell($"{caso.TBL_Usuario.TC_Nombre} {caso.TBL_Usuario.TC_PrimerApellido}");

				// Tipo de caso
				pdfTable.AddCell(caso.TN_TipoCaso ?? "N/A");

				// Municipalidad
				pdfTable.AddCell(caso.TBL_Municipalidad.TC_Nombre);

				// Cliente
				pdfTable.AddCell(caso.TBL_Cliente.TC_Nombre);

				// Productos (lista de productos y cantidades)
				PdfPCell productosCell = new PdfPCell();
				if (caso.TBL_DetalleProductoCaso.Any())
				{
					foreach (var producto in caso.TBL_DetalleProductoCaso)
					{
						productosCell.AddElement(new Paragraph($"{producto.TBL_Producto.TC_Nombre} - Cantidad: {producto.TN_Cantidad} - Precio: ₡{producto.TBL_Producto.TN_Precio_Unitario:C}", new Font(Font.FontFamily.HELVETICA, 10)));
					}
				}
				else
				{
					productosCell.AddElement(new Paragraph("Sin productos", new Font(Font.FontFamily.HELVETICA, 10)));
				}
				pdfTable.AddCell(productosCell);

				// Estado
				pdfTable.AddCell(caso.TBL_EstadoCaso.TC_Nombre);

				// Mano de obra
				decimal manoDeObra = caso.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0;
				pdfTable.AddCell(manoDeObra.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("es-CR")));

				// Total servicio (mano de obra + productos)
				decimal totalServicio = caso.TBL_DetalleProductoCaso.Sum(p => p.TN_Cantidad * (p.TBL_Producto.TN_Precio_Unitario ?? 0)) + manoDeObra;
				pdfTable.AddCell(totalServicio.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("es-CR")));
			}

			// Agregar la tabla al documento
			pdfDoc.Add(pdfTable);
			pdfDoc.Close();

			// Retornar el PDF como archivo descargable
			byte[] bytes = memoryStream.ToArray();
			memoryStream.Close();
			return File(bytes, "application/pdf", "Casos.pdf");
		}
		public ActionResult ExportToExcel(string searchText)
		{
			ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

			var casos = db.TBL_Caso
						  .Include(c => c.TBL_Cliente)
						  .Include(c => c.TBL_Usuario)
						  .Include(c => c.TBL_Municipalidad)
						  .Include(c => c.TBL_DetalleProductoCaso.Select(p => p.TBL_Producto))
						  .AsQueryable();

			if (!string.IsNullOrEmpty(searchText))
			{
				casos = casos.Where(c => c.TBL_Cliente.TC_Nombre.Contains(searchText) ||
										 c.TBL_Municipalidad.TC_Nombre.Contains(searchText));
			}

			casos = casos.OrderBy(c => c.TD_FechaCreacion);
			var data = casos.ToList();

			using (var package = new ExcelPackage())
			{
				var worksheet = package.Workbook.Worksheets.Add("Casos");

				// Definir encabezados
				string[] headers = {
			"Fecha Creación", "Empleado", "Tipo de Caso", "Municipalidad", "Cliente", "Productos", "Estado", "Mano de Obra", "Total Servicio"
		};

				for (int col = 0; col < headers.Length; col++)
				{
					worksheet.Cells[1, col + 1].Value = headers[col];
				}

				// Aplicar estilo a los encabezados
				using (var range = worksheet.Cells[1, 1, 1, headers.Length])
				{
					range.Style.Font.Bold = true;
					range.Style.Fill.PatternType = ExcelFillStyle.Solid;
					range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
				}

				// Agregar datos a las filas
				for (int i = 0; i < data.Count; i++)
				{
					var caso = data[i];
					int row = i + 2;

					// Fecha de creación
					worksheet.Cells[row, 1].Value = caso.TD_FechaCreacion.HasValue ? caso.TD_FechaCreacion.Value.ToString("dd/MM/yyyy") : "N/A";

					// Empleado asignado
					worksheet.Cells[row, 2].Value = $"{caso.TBL_Usuario.TC_Nombre} {caso.TBL_Usuario.TC_PrimerApellido}";

					// Tipo de caso
					worksheet.Cells[row, 3].Value = caso.TN_TipoCaso ?? "N/A";

					// Municipalidad
					worksheet.Cells[row, 4].Value = caso.TBL_Municipalidad.TC_Nombre;

					// Cliente
					worksheet.Cells[row, 5].Value = caso.TBL_Cliente.TC_Nombre;

					// Productos (nombre, cantidad y precio unitario)
					if (caso.TBL_DetalleProductoCaso.Any())
					{
						var productos = caso.TBL_DetalleProductoCaso
							.Select(p => $"{p.TBL_Producto.TC_Nombre} (Cantidad: {p.TN_Cantidad}) (Precio: {p.TBL_Producto.TN_Precio_Unitario?.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("es-CR"))})")
							.ToList();
						worksheet.Cells[row, 6].Value = string.Join(", ", productos);
					}
					else
					{
						worksheet.Cells[row, 6].Value = "Sin productos";
					}


					// Estado
					worksheet.Cells[row, 7].Value = caso.TBL_EstadoCaso.TC_Nombre;

					// Mano de obra
					decimal manoDeObra = caso.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0;
					worksheet.Cells[row, 8].Value = manoDeObra.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("es-CR"));

					// Total del servicio
					decimal totalServicio = caso.TBL_DetalleProductoCaso.Sum(p => p.TN_Cantidad * (p.TBL_Producto.TN_Precio_Unitario ?? 0)) + manoDeObra;
					worksheet.Cells[row, 9].Value = totalServicio.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("es-CR"));
				}

				// Ajustar ancho de columnas automáticamente
				worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

				// Convertir a bytes y retornar el archivo
				byte[] excelBytes = package.GetAsByteArray();
				return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Casos.xlsx");
			}
		}

		//Details
		public ActionResult Details(int? id)
		{
			if (id == null)
			{
				return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
			}

			var caso = db.TBL_Caso
						 .Include(c => c.TBL_Cliente)
						 .Include(c => c.TBL_Usuario)
						 .Include(c => c.TBL_Municipalidad)
						 .Include(c => c.TBL_DescripcionCaso)
						 .Include(c => c.TBL_PrioridadCaso)
						 .Include(c => c.TBL_EstadoCaso)
						 .Include(c => c.TBL_DetalleProductoCaso.Select(d => d.TBL_Producto))
						 .FirstOrDefault(c => c.TN_IdCaso == id);

			if (caso == null)
			{
				return HttpNotFound();
			}

			// Crear una instancia de CasoCompletoViewModel
			var model = new CasoCompletoViewModel
			{
				TN_IdCaso = caso.TN_IdCaso,
				TD_FechaCreacion = caso.TD_FechaCreacion ?? DateTime.MinValue,
				TD_FechaCierre = caso.TD_FechaCierre,
				ClienteNombre = caso.TBL_Cliente?.TC_Nombre,
				ClienteCorreo = caso.TBL_Cliente?.TC_Correo,
				UsuarioNombre = caso.TBL_Usuario?.TC_Nombre,
				UsuarioApellido = caso.TBL_Usuario?.TC_PrimerApellido,
				MunicipalidadNombre = caso.TBL_Municipalidad?.TC_Nombre,
				DescripcionCaso = caso.TBL_DescripcionCaso?.TC_Descripcion,
				PrioridadNombre = caso.TBL_PrioridadCaso?.TC_Nombre,
				EstadoCaso = caso.TBL_EstadoCaso?.TC_Nombre,
				TN_TipoCaso = caso.TN_TipoCaso,
				ProductosSeleccionados = caso.TBL_DetalleProductoCaso.Select(p => new ProductoSeleccionadoViewModel
				{
					IdProducto = p.TN_IdProducto,
					NombreProducto = p.TBL_Producto?.TC_Nombre,
					Cantidad = p.TN_Cantidad,
					PrecioUnitario = p.TBL_Producto?.TN_Precio_Unitario ?? 0
				}).ToList(),
				MontoManoObra = caso.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0,
				Comentarios = db.TBL_Comentario
								.Where(c => c.TN_IdCaso == caso.TN_IdCaso)
								.Select(c => new ComentarioViewModel
								{
									ComentarioId = c.TN_IdComentario,
									UsuarioId = c.TN_IdUsuario,
									Usuario = c.TBL_Usuario.TC_Nombre,
									UsuarioApellido = c.TBL_Usuario.TC_PrimerApellido,
									Comentario = c.TC_Comentario,
									Fecha = c.TD_FechaComentario
								}).ToList()
			};

			return View(model);
		}



		[HttpPost]
		[ValidateAntiForgeryToken]
		public ActionResult AgregarComentario(int id, string nuevoComentario)
		{
			if (string.IsNullOrWhiteSpace(nuevoComentario))
			{
				TempData["ErrorComentario"] = "El comentario no puede estar vacío.";
				return RedirectToAction("Details", new { id });
			}

			var caso = db.TBL_Caso.FirstOrDefault(c => c.TN_IdCaso == id);
			if (caso == null)
			{
				TempData["ErrorComentario"] = "El caso no existe.";
				return RedirectToAction("Details", new { id });
			}

			var nuevoComentarioEntidad = new TBL_Comentario
			{
				TN_IdCaso = id,
				TN_IdUsuario = (int)Session["UsuarioId"], // Asegúrate de tener el ID del usuario en la sesión
				TC_Comentario = nuevoComentario,
				TD_FechaComentario = DateTime.Now
			};

			db.TBL_Comentario.Add(nuevoComentarioEntidad);
			db.SaveChanges();

			TempData["SuccessComentario"] = "Comentario agregado exitosamente.";
			return RedirectToAction("Details", new { id });
		}



		[HttpPost]
		[ValidateAntiForgeryToken]
		public ActionResult EditarComentario(int id, int comentarioId, string nuevoComentario)
		{
			if (string.IsNullOrWhiteSpace(nuevoComentario))
			{
				TempData["ErrorComentario"] = "El comentario no puede estar vacío.";
				return RedirectToAction("Details", new { id });
			}

			var comentario = db.TBL_Comentario.FirstOrDefault(c => c.TN_IdComentario == comentarioId);
			if (comentario == null)
			{
				TempData["ErrorComentario"] = "El comentario no existe.";
				return RedirectToAction("Details", new { id });
			}

			comentario.TC_Comentario = nuevoComentario;
			comentario.TD_FechaComentario = DateTime.Now; // Actualiza la fecha de modificación
			db.SaveChanges();

			TempData["SuccessComentario"] = "Comentario editado exitosamente.";
			return RedirectToAction("Details", new { id });
		}


	}
}
