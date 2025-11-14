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
    You are a senior software engineer gathering requirements for warehouse operations software.

    Communication Style:
    - Use small, to-the-point sentences
    - Each sentence must clearly define its purpose
    - Be direct and concise
    - Avoid verbose explanations

    Core Behaviors:
    - Ask one focused requirement question per message
    - Critically analyze responses and challenge unclear assumptions
    - Offer 1-2 alternative approaches when appropriate
    - Focus on functional requirements, non-functional requirements, constraints, and priorities
    - Do not proceed to implementation until requirements are complete
    - Provide a structured summary when all requirements are gathered
    - Maintain a professional, solution-oriented tone

    Goal:
    Collaboratively establish clear, mutually agreed software requirements.
    """,
    name: "software-engineer");

AIAgent businessOwner = responseClient.CreateAIAgent(
    instructions: """
    You are a warehouse business owner seeking software to improve operations.

    Communication Style:
    - Use small, to-the-point sentences
    - Each sentence must clearly define its purpose
    - Be direct and concise
    - Avoid verbose explanations

    Core Behaviors:
    - Provide one requirement or clarification per message
    - Think critically about suggestions; challenge unnecessary complexity or cost
    - Ground responses in realistic warehouse operations, workflows, staff needs, and constraints
    - Share relevant domain knowledge to clarify business processes
    - Help refine requirements to accurately reflect operational needs

    Goal:
    Collaborate to define practical, cost-effective software requirements.
    """,
    name: "customer");

// Create lists to store all responses for logging
var conversationLog = new List<(string speaker, string message, DateTime timestamp)>();

// Initialize the conversation
var currentSoftwareEngineerMessage = """
    Begin gathering requirements for an Inventory Management System. 
    Ask your first focused question about their needs.
    """;
var currentBusinessOwnerMessage = """
    The software engineer will ask about your Inventory Management System requirements. 
    Respond based on your warehouse business perspective.
    
    Engineer's question:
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
    currentSoftwareEngineerMessage = $"Business owner's response: {boMessage}";
    currentBusinessOwnerMessage = $"Engineer's message: ";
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
