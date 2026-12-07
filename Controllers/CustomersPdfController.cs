using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SimpleShop.Models;

namespace SimpleShop.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomersPdfController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public CustomersPdfController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet]
        public Task<IActionResult> Index() => Download();

        [HttpGet]
        public async Task<IActionResult> Download()
        {
            var customers = (await _userManager.GetUsersInRoleAsync("Customer"))
                .OrderBy(c => c.FullName)
                .ThenBy(c => c.Email)
                .ToList();

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Text("SimpleShop - Customer List")
                            .FontSize(18)
                            .Bold()
                            .FontColor(Colors.Blue.Darken2);

                        col.Item().Text($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm} | Total Customers: {customers.Count}")
                            .FontSize(9)
                            .FontColor(Colors.Grey.Darken1);

                        col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                    });

                    page.Content().PaddingVertical(12).Element(content =>
                    {
                        if (customers.Count == 0)
                        {
                            content.Text("No customers found.")
                                .Italic()
                                .FontColor(Colors.Grey.Darken1);
                            return;
                        }

                        content.Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(3);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCellStyle).Text("ID").Bold();
                                header.Cell().Element(HeaderCellStyle).Text("Full Name").Bold();
                                header.Cell().Element(HeaderCellStyle).Text("Email").Bold();
                            });

                            foreach (var customer in customers)
                            {
                                table.Cell().Element(BodyCellStyle).Text(customer.Id);
                                table.Cell().Element(BodyCellStyle).Text(customer.FullName);
                                table.Cell().Element(BodyCellStyle).Text(customer.Email ?? "");
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf();

            return File(pdfBytes, "application/pdf", $"customers-{DateTime.Now:yyyyMMdd}.pdf");
        }

        private static IContainer HeaderCellStyle(IContainer container) =>
            container
                .Background(Colors.Grey.Lighten3)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten1)
                .Padding(6);

        private static IContainer BodyCellStyle(IContainer container) =>
            container
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(6);
    }
}

