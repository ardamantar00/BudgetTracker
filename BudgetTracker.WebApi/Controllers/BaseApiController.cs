using System.Security.Claims;
using BudgetTracker.Business.Concrete;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected string CurrentUserId
    {
        get
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(id))
                throw new BusinessException("Oturum bulunamadı", 401);
            return id;
        }
    }
}
