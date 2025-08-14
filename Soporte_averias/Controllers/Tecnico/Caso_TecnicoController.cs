using Soporte_averias.Models;
using Soporte_averias.Permissions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using System.Security.Principal;
using PagedList;
using iTextSharp.text.pdf;
using iTextSharp.text;
using System.IO;
using OfficeOpenXml.Style;
using OfficeOpenXml;

namespace Soporte_averias.Controllers.Tecnico
{
	[ValidarSesionAttribute]
	[PermisosRol(Rol.Tecnico)]
	public class Caso_TecnicoController : Controller
	{
		private SOPORTEEntities3 db = new SOPORTEEntities3();

		// GET: Caso_Tecnico
		public ActionResult Index(int? page, string selectEstado)
		{


			int pageSize = 10; // Tamaño de página
			int pageNumber = page ?? 1;

			// Consulta base
			var query = db.TBL_Caso
				.Include(c => c.TBL_Cliente)
				.Include(c => c.TBL_Usuario)
				.Include(c => c.TBL_EstadoCaso)
				.Include(c => c.TBL_PrioridadCaso)
				.Include(c => c.TBL_DetalleProductoCaso.Select(p => p.TBL_Producto))
				.AsQueryable();

			//Llenar ViewBag con estados
			ViewBag.Estados = new SelectList(db.TBL_EstadoCaso.Select(e => e.TC_Nombre).ToList(), selectEstado);


			// Filtrar por estado si está seleccionado
			if (!string.IsNullOrWhiteSpace(selectEstado))
			{
				query = query.Where(c => c.TBL_EstadoCaso.TC_Nombre == selectEstado);
			}

			// Mapeo al ViewModel
			var casos = query
				.OrderBy(c => c.TN_IdCaso) // Ordenar por ID del caso
				.ToList()
				.Select(c => new CasoTecnicoViewModel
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
            ViewBag.SelectEstado = selectEstado;

            // Retornar la página actual
            return View(casos);
		}


		public ActionResult Details(int id)
		{
			var caso = db.TBL_Caso
				.Include(c => c.TBL_Cliente)
				.Include(c => c.TBL_Usuario)
				.Include(c => c.TBL_EstadoCaso)
				.Include(c => c.TBL_PrioridadCaso)
				.Include(c => c.TBL_Municipalidad)
				.Include(c => c.TBL_DetalleProductoCaso.Select(p => p.TBL_Producto))
				.Include(c => c.TBL_Comentario.Select(com => com.TBL_Usuario)) // Incluir comentarios asociados al caso
				.FirstOrDefault(c => c.TN_IdCaso == id);

			if (caso == null)
				return HttpNotFound();



			var viewModel = new CasoTecnicoViewModel
			{
				TN_IdCaso = caso.TN_IdCaso,
				TD_FechaCreacion = caso.TD_FechaCreacion ?? DateTime.MinValue,
				TD_FechaCierre = caso.TD_FechaCierre,
				ClienteNombre = caso.TBL_Cliente?.TC_Nombre,
				ClienteCorreo = caso.TBL_Cliente?.TC_Correo,
				UsuarioNombre = caso.TBL_Usuario.TC_Nombre,
				UsuarioApellido = caso.TBL_Usuario.TC_PrimerApellido,
				DescripcionCaso = caso.TBL_DescripcionCaso?.TC_Descripcion,
				EstadoCaso = caso.TBL_EstadoCaso?.TC_Nombre,
				PrioridadNombre = caso.TBL_PrioridadCaso?.TC_Nombre,
				MunicipalidadNombre = caso.TBL_Municipalidad?.TC_Nombre,
				TN_TipoCaso = caso.TN_TipoCaso,
				MontoManoObra = caso.TBL_DetalleProductoCaso.FirstOrDefault()?.TN_MontoManoObra ?? 0,
				ProductosSeleccionados = caso.TBL_DetalleProductoCaso.Select(p => new ProductoSeleccionadoViewModel
				{
					IdProducto = p.TN_IdProducto,
					NombreProducto = p.TBL_Producto.TC_Nombre,
					Cantidad = p.TN_Cantidad,
					PrecioUnitario = p.TBL_Producto.TN_Precio_Unitario ?? 0,
				}).ToList(),
				Comentarios = caso.TBL_Comentario.Select(com => new ComentarioViewModel
				{
					ComentarioId = com.TN_IdComentario,
					Comentario = com.TC_Comentario,
					Fecha = com.TD_FechaComentario,
					Usuario = com.TBL_Usuario.TC_Nombre,
					UsuarioApellido = com.TBL_Usuario.TC_PrimerApellido,
					UsuarioId = com.TN_IdUsuario
				}).ToList()
			};

			return View(viewModel);
		}


		//POST: Caso_Tecnico/EditarComentario
		[HttpPost]
		public ActionResult EditarComentario(int id, int comentarioId, string nuevoComentario)
		{
			if (string.IsNullOrWhiteSpace(nuevoComentario))
			{
				TempData["Error"] = "El comentario no puede estar vacío.";
				return RedirectToAction("Details", new { id });
			}

			var comentario = db.TBL_Comentario.FirstOrDefault(c => c.TN_IdComentario == comentarioId);
			if (comentario == null)
			{
				TempData["Error"] = "El comentario no existe.";
				return RedirectToAction("Details", new { id });
			}

			// Validar que el comentario pertenece al técnico actual
			var tecnicoId = (int)Session["TecnicoId"];
			if (comentario.TN_IdUsuario != tecnicoId)
			{
				TempData["Error"] = "No tienes permiso para editar este comentario.";
				return RedirectToAction("Details", new { id });
			}

			// Actualizar el comentario
			comentario.TC_Comentario = nuevoComentario;
			comentario.TD_FechaComentario = DateTime.Now; // Actualiza la fecha del comentario
			db.SaveChanges();

			TempData["Success"] = "Comentario actualizado correctamente.";
			return RedirectToAction("Details", new { id });
		}



		// POST: Caso_Tecnico/AgregarComentario
		[HttpPost]
		public ActionResult AgregarComentario(int id, string comentario)
		{
			if (string.IsNullOrWhiteSpace(comentario))
			{
				TempData["Error"] = "El comentario no puede estar vacío.";
				return RedirectToAction("Details", new { id });
			}

			// Crear un nuevo comentario
			var nuevoComentario = new TBL_Comentario
			{
				TN_IdCaso = id,
				TN_IdUsuario = ((Usuarios)Session["usuario"]).TN_IdUsuario, // ID del técnico desde la sesión
				TC_Comentario = comentario,
				TD_FechaComentario = DateTime.Now
			};

			db.TBL_Comentario.Add(nuevoComentario);
			db.SaveChanges();

			TempData["Success"] = "Comentario agregado correctamente.";
			return RedirectToAction("Details", new { id });
		}

		public ActionResult CerrarCaso(int id)
		{
			var caso = db.TBL_Caso.FirstOrDefault(c => c.TN_IdCaso == id);

			if (caso == null)
			{
				TempData["Error"] = "El caso no existe.";
				return RedirectToAction("Index");
			}

			// Cambiar el estado a "Cerrados"
			var estadoCerrado = db.TBL_EstadoCaso.FirstOrDefault(e => e.TC_Nombre.Equals("Cerrados", StringComparison.OrdinalIgnoreCase));
			if (estadoCerrado != null)
			{
				caso.TN_IdEstadoCaso = estadoCerrado.TN_IdEstadoCaso;
				caso.TD_FechaCierre = DateTime.Now;
				db.SaveChanges();

				TempData["Success"] = "El caso fue cerrado correctamente.";
			}
			else
			{
				TempData["Error"] = "No se pudo cambiar el estado del caso.";
			}

			return RedirectToAction("Index");
		}



		//ExportToPdf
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
			return File(bytes, "application/pdf", "Casos_tecnico.pdf");
		}


		//ExportToExcel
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
				return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Casos_tecnico.xlsx");
			}
		}


	}
}
