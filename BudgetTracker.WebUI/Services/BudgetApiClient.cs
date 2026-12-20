using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;

namespace BudgetTracker.WebUI.Services;

public interface IBudgetApiClient
{
    Task<ApiResponse<UserProfileDto>> RegisterAsync(RegisterDto dto);
    Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginDto dto);
    Task<ApiResponse<ProfileOverviewDto>> GetProfileAsync();

    Task<ApiResponse<DashboardOverviewDto>> GetDashboardAsync(string? month);

    Task<ApiResponse<List<TransactionDto>>> GetTransactionsAsync(TransactionFilterDto filter);
    Task<ApiResponse<TransactionActionResultDto>> CreateTransactionAsync(TransactionCreateDto dto);
    Task<ApiResponse<TransactionActionResultDto>> UpdateTransactionAsync(string id, TransactionUpdateDto dto);
    Task<ApiResponse<TransactionActionResultDto>> DeleteTransactionAsync(string id);

    Task<ApiResponse<List<LimitOverviewRowDto>>> GetLimitsAsync(string month);
    Task<ApiResponse<List<AlertDto>>> GetAlertsAsync(string month);
    Task<ApiResponse<BudgetLimitDto>> UpsertLimitAsync(LimitUpsertDto dto);
    Task<ApiResponse<object>> DeleteLimitAsync(Category category);

    Task<ApiResponse<List<SavingsGoalDto>>> GetGoalsAsync();
    Task<ApiResponse<SavingsGoalDto>> CreateGoalAsync(GoalCreateDto dto);
    Task<ApiResponse<GoalActionResultDto>> AllocateGoalAsync(string id, GoalAllocateDto dto);
    Task<ApiResponse<object>> DeleteGoalAsync(string id);

    Task<ApiResponse<string>> ExportBackupAsync();
    Task<ApiResponse<object>> ImportBackupAsync(string jsonContent);
}

/// <summary>
/// WebUI katmanından WebApi katmanına JWT Bearer token ile istek atan Typed HttpClient servisi.
/// </summary>
public class BudgetApiClient : IBudgetApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public BudgetApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    private void AttachJwt()
    {
        var token = _httpContextAccessor.HttpContext?.Session.GetString("JwtToken");
        _http.DefaultRequestHeaders.Authorization = !string.IsNullOrWhiteSpace(token)
            ? new AuthenticationHeaderValue("Bearer", token)
            : null;
    }

    private async Task<ApiResponse<T>> ReadResponseAsync<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _httpContextAccessor.HttpContext?.Session.Clear();
        }

        try
        {
            var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOptions);
            if (body is not null)
                return body;
        }
        catch
        {
            // JSON okunamazsa genel hata dön
        }

        return ApiResponse<T>.Fail($"Sunucu yanıtı işlenemedi ({(int)response.StatusCode}).");
    }

    public async Task<ApiResponse<UserProfileDto>> RegisterAsync(RegisterDto dto)
    {
        var res = await _http.PostAsJsonAsync("api/auth/register", dto);
        return await ReadResponseAsync<UserProfileDto>(res);
    }

    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        var res = await _http.PostAsJsonAsync("api/auth/login", dto);
        return await ReadResponseAsync<AuthResponseDto>(res);
    }

    public async Task<ApiResponse<ProfileOverviewDto>> GetProfileAsync()
    {
        AttachJwt();
        var res = await _http.GetAsync("api/auth/profile");
        return await ReadResponseAsync<ProfileOverviewDto>(res);
    }

    public async Task<ApiResponse<DashboardOverviewDto>> GetDashboardAsync(string? month)
    {
        AttachJwt();
        var url = string.IsNullOrWhiteSpace(month) ? "api/reports/dashboard" : $"api/reports/dashboard?month={Uri.EscapeDataString(month)}";
        var res = await _http.GetAsync(url);
        return await ReadResponseAsync<DashboardOverviewDto>(res);
    }

    public async Task<ApiResponse<List<TransactionDto>>> GetTransactionsAsync(TransactionFilterDto filter)
    {
        AttachJwt();
        var qs = new List<string>();
        if (filter.Category.HasValue) qs.Add($"category={(int)filter.Category.Value}");
        if (filter.Type.HasValue) qs.Add($"type={(int)filter.Type.Value}");
        if (!string.IsNullOrWhiteSpace(filter.Month)) qs.Add($"month={Uri.EscapeDataString(filter.Month)}");
        var url = qs.Count > 0 ? $"api/transactions?{string.Join("&", qs)}" : "api/transactions";
        var res = await _http.GetAsync(url);
        return await ReadResponseAsync<List<TransactionDto>>(res);
    }

    public async Task<ApiResponse<TransactionActionResultDto>> CreateTransactionAsync(TransactionCreateDto dto)
    {
        AttachJwt();
        var res = await _http.PostAsJsonAsync("api/transactions", dto);
        return await ReadResponseAsync<TransactionActionResultDto>(res);
    }

    public async Task<ApiResponse<TransactionActionResultDto>> UpdateTransactionAsync(string id, TransactionUpdateDto dto)
    {
        AttachJwt();
        var res = await _http.PutAsJsonAsync($"api/transactions/{Uri.EscapeDataString(id)}", dto);
        return await ReadResponseAsync<TransactionActionResultDto>(res);
    }

    public async Task<ApiResponse<TransactionActionResultDto>> DeleteTransactionAsync(string id)
    {
        AttachJwt();
        var res = await _http.DeleteAsync($"api/transactions/{Uri.EscapeDataString(id)}");
        return await ReadResponseAsync<TransactionActionResultDto>(res);
    }

    public async Task<ApiResponse<List<LimitOverviewRowDto>>> GetLimitsAsync(string month)
    {
        AttachJwt();
        var res = await _http.GetAsync($"api/limits?month={Uri.EscapeDataString(month)}");
        return await ReadResponseAsync<List<LimitOverviewRowDto>>(res);
    }

    public async Task<ApiResponse<List<AlertDto>>> GetAlertsAsync(string month)
    {
        AttachJwt();
        var res = await _http.GetAsync($"api/limits/alerts?month={Uri.EscapeDataString(month)}");
        return await ReadResponseAsync<List<AlertDto>>(res);
    }

    public async Task<ApiResponse<BudgetLimitDto>> UpsertLimitAsync(LimitUpsertDto dto)
    {
        AttachJwt();
        var res = await _http.PutAsJsonAsync("api/limits", dto);
        return await ReadResponseAsync<BudgetLimitDto>(res);
    }

    public async Task<ApiResponse<object>> DeleteLimitAsync(Category category)
    {
        AttachJwt();
        var res = await _http.DeleteAsync($"api/limits/{(int)category}");
        return await ReadResponseAsync<object>(res);
    }

    public async Task<ApiResponse<List<SavingsGoalDto>>> GetGoalsAsync()
    {
        AttachJwt();
        var res = await _http.GetAsync("api/goals");
        return await ReadResponseAsync<List<SavingsGoalDto>>(res);
    }

    public async Task<ApiResponse<SavingsGoalDto>> CreateGoalAsync(GoalCreateDto dto)
    {
        AttachJwt();
        var res = await _http.PostAsJsonAsync("api/goals", dto);
        return await ReadResponseAsync<SavingsGoalDto>(res);
    }

    public async Task<ApiResponse<GoalActionResultDto>> AllocateGoalAsync(string id, GoalAllocateDto dto)
    {
        AttachJwt();
        var res = await _http.PostAsJsonAsync($"api/goals/{Uri.EscapeDataString(id)}/allocate", dto);
        return await ReadResponseAsync<GoalActionResultDto>(res);
    }

    public async Task<ApiResponse<object>> DeleteGoalAsync(string id)
    {
        AttachJwt();
        var res = await _http.DeleteAsync($"api/goals/{Uri.EscapeDataString(id)}");
        return await ReadResponseAsync<object>(res);
    }

    public async Task<ApiResponse<string>> ExportBackupAsync()
    {
        AttachJwt();
        var res = await _http.GetAsync("api/backup/export");
        return await ReadResponseAsync<string>(res);
    }

    public async Task<ApiResponse<object>> ImportBackupAsync(string jsonContent)
    {
        AttachJwt();
        var res = await _http.PostAsJsonAsync("api/backup/import", new { jsonContent });
        return await ReadResponseAsync<object>(res);
    }
}
