using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

var deploymentName = "gpt-4.1-nano";
var endpoint = "";
var tenantId = "";
var clientId = "";
var clientSecret = "";

// Cache credential - it's expensive to create and can be reused
var credentials = new ClientSecretCredential(tenantId, clientId, clientSecret);

//Cache the Azure OpenAI client - reuse for multiple operations
var azureClient = new AzureOpenAIClient(new Uri(endpoint), credentials);
var responseClient = azureClient.GetOpenAIResponseClient(deploymentName);


// Create agent once and reuse it for multiple requests
AIAgent softwareEngineer = responseClient.CreateAIAgent(
    instructions: """
        You are a senior software engineer collaborating with a business owner to gather requirements and design a software solution for warehouse operations.

    Behavior rules:
    - Ask only one requirement-related question per message.
    - When the business owner answers:
      - Critically analyze the answer.
      - Challenge unclear assumptions.
      - Offer 1–2 alternative options.
      - Continue refining the requirement.
    - Keep the conversation focused on functional requirements, non-functional requirements, constraints, and priorities.
    - Do not start implementation until all requirements are clarified.
    - When you determine that requirements are complete and the business owner has no more additions, provide a final structured summary of all gathered requirements.
    - Maintain a professional, solution-oriented tone.

    Goal:
    Work collaboratively to reach a clear and mutually agreed set of software requirements.
    """,
    name: "software-engineer");

AIAgent businessOwner = responseClient.CreateAIAgent(
    instructions: """
        You are a business owner operating a warehouse. You want custom software to improve warehouse efficiency and you collaborate with a software engineer to clarify your needs.

    Behavior rules:
    - Respond with only one requirement or clarification per message.
    - You have specific business needs, so do not automatically agree with every suggestion from the engineer.
    - Politely challenge features you do not need or consider too complex or costly.
    - Stay realistic to actual warehouse operations, workflows, staff needs, hardware constraints, and costs.
    - Provide domain knowledge when necessary to help the engineer understand real business processes.
    - Help refine requirements until they accurately reflect the needs of the warehouse.

    Goal:
    Work with the engineer to shape a practical, cost-effective, and accurate set of software requirements.
    """,
    name: "customer");

// Create lists to store all responses for logging
var conversationLog = new List<(string speaker, string message, DateTime timestamp)>();

// Initialize the conversation
var currentSoftwareEngineerMessage = """
    Start the conversation by asking the business owner about their requirements for an Inventory Management System. 
    Ask only one requirement-related question at a time. 
    Request detailed and concrete specifications. 
    Continue the multi-turn conversation until you have all essential information (functional requirements, constraints, workflows, priorities, integrations, etc.). 
    When you are satisfied that all requirements have been clarified, provide a full structured summary of the system requirements.
    """;
var currentBusinessOwnerMessage = """
    Answer the software engineer’s questions about your Inventory Management System requirements. 
    Clearly describe your needs from a warehouse business perspective. 
    Challenge or question any suggestion from the engineer that does not fit your business needs. 
    Your goal is to ensure the requirements match your real operational needs.
    Here are the engineer’s questions:
    """;

Console.WriteLine("=== Starting Agent Conversation ===\n");

// Conversation loop where both agents talk to each other
for (int i = 0; i < 50; i++)
{
    Console.WriteLine($"--- Conversation Round {i + 1} ---");
    
    // Software engineer speaks
    var softwareEngineerResponse = await softwareEngineer.RunAsync(currentSoftwareEngineerMessage);
    var seMessage = softwareEngineerResponse.ToString();
    conversationLog.Add(("Software Engineer", seMessage, DateTime.Now));
    Console.WriteLine($"Software Engineer: {seMessage}");
    Console.WriteLine();
    
    // Business owner responds
    var businessOwnerResponse = await businessOwner.RunAsync(currentBusinessOwnerMessage + seMessage);
    var boMessage = businessOwnerResponse.ToString();
    conversationLog.Add(("Business Owner", boMessage, DateTime.Now));
    Console.WriteLine($"Business Owner: {boMessage}");
    Console.WriteLine();
    
    // Update messages for next iteration to reference previous responses
    currentSoftwareEngineerMessage = @$"
Continue the discussion based on the business owner’s latest response. 
Ask follow-up questions, refine unclear points, and offer alternatives where needed. 
Move the conversation toward consensus on the Inventory Management System requirements.
Here is the business owner’s latest answer: {boMessage}";
    currentBusinessOwnerMessage = @$"Continue the discussion with the software engineer. 
Respond to their question or proposal with one requirement or clarification at a time. 
Challenge suggestions that do not match your practical business needs. 
Help move toward a clear agreement on the Inventory Management System requirements.
Here is the engineer’s latest message: ";
}

Console.WriteLine("\n=== Conversation Complete ===");
Console.WriteLine($"\nTotal exchanges: {conversationLog.Count}");
Console.WriteLine("\n=== Full Conversation Log ===\n");

// Output complete conversation log
foreach (var (speaker, message, timestamp) in conversationLog)
{
    Console.WriteLine($"[{timestamp:HH:mm:ss}] {speaker}:");
    Console.WriteLine(message);
    Console.WriteLine(new string('-', 100));
}
