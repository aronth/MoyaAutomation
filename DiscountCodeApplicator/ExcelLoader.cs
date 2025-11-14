using System.Text.RegularExpressions;
using OfficeOpenXml;
using LicenseContext = OfficeOpenXml.LicenseContext;

namespace DiscountCodeApplicator
{
    public class ExcelLoader
    {
        private readonly string _excelFilePath;

        public ExcelLoader(string filePath)
        {
            _excelFilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        }

        public async Task<IEnumerable<UserRowRecord>> Load()
        {
            ExcelPackage.License.SetNonCommercialPersonal("Aron Þór Sigurgeirsson");

            if (!File.Exists(_excelFilePath))
                throw new FileNotFoundException($"Excel file not found at '{_excelFilePath}'");

            var result = new List<UserRowRecord>();

            await Task.Run(() =>
            {
                using var package = new ExcelPackage(new FileInfo(_excelFilePath));
                var worksheet = package.Workbook.Worksheets.FirstOrDefault();

                if (worksheet == null)
                    throw new InvalidOperationException("Excel file contains no worksheets.");

                var rowCount = worksheet.Dimension?.Rows ?? 0;
                if (rowCount < 2)
                    throw new InvalidOperationException("Excel file must contain at least one data row below the header.");

                // Map header indices
                var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                int colCount = worksheet.Dimension.Columns;

                for (int col = 1; col <= colCount; col++)
                {
                    var header = worksheet.Cells[1, col].Text?.Trim();
                    if (!string.IsNullOrWhiteSpace(header))
                        headers[header] = col;
                }

                int nameCol  = FindHeader(headers, "Name", "Nafn");
                int phoneCol = FindHeader(headers, "Phone", "Sími", "Símanúmer", "PhoneNumber");

                if (nameCol == -1 || phoneCol == -1)
                    throw new InvalidOperationException("Excel must have columns for 'Name/Nafn' and 'Phone/Sími/Símanúmer'.");

                for (int row = 2; row <= rowCount; row++)
                {
                    string name  = worksheet.Cells[row, nameCol].Text?.Trim() ?? "";
                    string phone = worksheet.Cells[row, phoneCol].Text?.Trim() ?? "";

                    if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(phone))
                        continue; // skip empty rows

                    phone = NormalizePhoneNumber(phone);

                    result.Add(new UserRowRecord(name, phone));
                }
            });

            return result;
        }

        private static int FindHeader(Dictionary<string, int> headers, params string[] keys)
        {
            foreach (var key in keys)
                if (headers.TryGetValue(key, out var idx))
                    return idx;
            return -1;
        }

        private static string NormalizePhoneNumber(string phone)
        {
            // Remove everything that is not a digit
            var digits = Regex.Replace(phone, @"\D", "");

            return digits;
        }
    }

    public record UserRowRecord(string Name, string PhoneNumber);
}
