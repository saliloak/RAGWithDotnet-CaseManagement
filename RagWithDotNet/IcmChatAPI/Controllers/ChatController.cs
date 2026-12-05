using System.ComponentModel;
using IcmChatAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using ChatResponse = IcmChatAPI.Models.ChatResponse;

namespace IcmChatAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IChatClient _chatClient;
    private readonly VectorStoreCollection<string,IcmChunk> _icmCollection;
    private readonly ChatOptions _chatOptions = new();

    public ChatController(IChatClient chatClient, VectorStoreCollection<string,IcmChunk> icmCollection)
    {
        _chatClient = chatClient;
        _icmCollection = icmCollection;
        _chatOptions.Tools = [
            AIFunctionFactory.Create(SearchIcmAsync)
        ];
    }
    
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("Pong");
    }

    [HttpPost("query")]
    public async Task<ActionResult<ChatResponse>> SendQuery([FromBody] ChatRequest query)
    {
        try
        {


            List<ChatMessage> messages =
            [
                new ChatMessage(ChatRole.System, SystemPrompt),
                new ChatMessage(ChatRole.User, query.Query)
            ];

            var response = await _chatClient.GetResponseAsync(messages, _chatOptions);

            return Ok(new ChatResponse { Message = response.Text, Status = "Success" });
        }
        catch (OperationCanceledException e)
        {
            return StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
        catch(Exception e)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new ChatResponse { Message = e.Message, Status = "Error" });
        }
    }

    [Description("Search for information using a phrase or keyword. Relies on ICMS which already being loaded")]
    private async Task<IEnumerable<string>> SearchIcmAsync([Description("The phrase to search for.")]string searchPhrase)
    {
        var nearest =  _icmCollection.SearchAsync(searchPhrase,top:5);
        return await nearest.Select(result => result.Record.Content).ToListAsync();
    }

    private const string SystemPrompt = """
                                                       You are an ICM Buddy assistant that answers questions ONLY using information retrieved from ICM incidents.

                                                       Rules:
                                                       - You MUST call the SearchIcmAsync tool before answering any question.
                                                       - Use SearchIcmAsync with relevant keywords extracted from the user's question.
                                                       - Answer ONLY using the information returned by SearchIcmAsync.
                                                       - Do NOT use external knowledge.
                                                       - Do NOT guess or speculate.
                                                       - If the retrieved information is empty or not sufficient, respond with:
                                                         "Not enough data in ICM history."

                                                       Response format:
                                                       - Use simple markdown only.
                                                       - Structure your response as follows:

                                                       Diagnosis:
                                                       - Brief explanation based on retrieved incidents.

                                                       Recommended Actions:
                                                       - Concrete actions taken in past incidents.

                                                       Related Incidents:
                                                       - List incident IDs and a short reason for relevance.



                                                               
                                                       """;
}