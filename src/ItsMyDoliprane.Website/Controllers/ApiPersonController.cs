using ItsMyDoliprane.Business;
using Microsoft.AspNetCore.Mvc;

namespace ItsMyDoliprane.Controllers;

[Route("api/person")]
public class ApiPersonController(ILogger<ApiPersonController> logger, UsePersons usePersons) : ApiController(logger)
{
    [HttpPut]
    public IActionResult Update([FromBody] UpdatePersonRequest request) {
        return Execute(() => {
            usePersons.UpdatePerson(request.Id, request.IsAdult, request.IsBebe);
        });
    }
}

public record UpdatePersonRequest(int Id, bool IsAdult, bool IsBebe);
