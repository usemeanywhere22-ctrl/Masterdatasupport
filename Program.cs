var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// API endpoint to get list of Excel files from wwwroot/data folder
app.MapGet("/api/files", async (HttpContext context) =>
{
    var folder = context.Request.Query["folder"].ToString();
    var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folder);

    if (!Directory.Exists(path))
    {
        Directory.CreateDirectory(path);
    }

    var files = Directory.GetFiles(path)
        .Where(f => f.EndsWith(".xlsx") || f.EndsWith(".xls") || f.EndsWith(".csv"))
        .Select(f => new
        {
            name = Path.GetFileName(f),
            size = new FileInfo(f).Length,
            modified = File.GetLastWriteTime(f)
        });

    return Results.Json(files);
});

// API endpoint to read master data from Excel file
app.MapGet("/api/masterdata", async (HttpContext context) =>
{
    var fileName = context.Request.Query["file"].ToString();

    if (string.IsNullOrEmpty(fileName))
    {
        return Results.BadRequest("File name is required");
    }

    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "data", fileName);

    if (!File.Exists(filePath))
    {
        return Results.NotFound($"File {fileName} not found in wwwroot/data folder");
    }

    try
    {
        // Read the Excel file using a simple approach
        var fileBytes = await File.ReadAllBytesAsync(filePath);

        // Return the file as base64 for client-side processing
        return Results.Json(new
        {
            success = true,
            fileName = fileName,
            fileData = Convert.ToBase64String(fileBytes),
            fileSize = fileBytes.Length
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            success = false,
            error = ex.Message
        });
    }
});

app.MapRazorPages(); // This is important for routing

app.Run();