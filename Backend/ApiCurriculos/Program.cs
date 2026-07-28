using ApiCurriculos.Services;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<ICurriculoService, CurriculoService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTudo", policy =>
    {
        policy.WithOrigins(
            "http://localhost:5500",      
            "http://127.0.0.1:5500",
            "http://localhost:5000",
            "null"                         
        )
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});

var conectarString = "Data Source=curriculos.db";

using var conexao = new SqliteConnection(conectarString);
conexao.Open();

var criarTabela = @"
CREATE TABLE IF NOT EXISTS Curriculos (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    NomeArquivo TEXT NOT NULL,
    Conteudo TEXT NOT NULL,
    DataUpload DATETIME DEFAULT CURRENT_TIMESTAMP
)";

using var comando = new SqliteCommand(criarTabela, conexao);
comando.ExecuteNonQuery();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// COMENTE ESTA LINHA PARA EVITAR O AVISO HTTPS
// app.UseHttpsRedirection();

app.UseCors("PermitirTudo");
app.UseAuthorization();
app.MapControllers();

app.Run();