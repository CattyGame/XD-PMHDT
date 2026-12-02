using System.Diagnostics;
using System.Text.Json;
using AURA.Analysis.Api.Upload;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
var config=new ConfigurationBuilder().AddJsonFile(args[0]).AddInMemoryCollection(new Dictionary<string,string?>{
    ["Services:Profile:BaseUrl"]="https://profile-api:8080",
    ["Services:Identity:BaseUrl"]="https://identity-api:8080"
}).Build();
var services=new ServiceCollection();
services.AddLogging();
services.AddSingleton<IConfiguration>(config);
services.AddAnalysisServiceClients(config);
using var provider=services.BuildServiceProvider();
var client=provider.GetRequiredService<IPatientAccessResolver>();
var request=new PatientAccessRequest(Guid.Parse(config["actor"]!),null,Guid.Parse(config["patient"]!),"ANALYSIS_READ");
using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(5));
var cold=Stopwatch.StartNew();var first=await client.ResolveAsync(request,timeout.Token);cold.Stop();if(!first.Allowed)throw new Exception("Positive authority required.");
var values=new List<double>();
for(var i=0;i<3500;i++){var timer=Stopwatch.StartNew();var decision=await client.ResolveAsync(request,timeout.Token);timer.Stop();if(!decision.Allowed)throw new Exception("Authority decision changed.");if(i>=500)values.Add(timer.Elapsed.TotalMilliseconds);}
var sorted=values.Order().ToArray();
Console.WriteLine(JsonSerializer.Serialize(new{scope="Production Analysis ProfileAccessClient and ServiceTokenProvider calling real Profile and Identity over trusted TLS in isolated Docker network, real PostgreSQL; user authority not cached",warmup=500,count=values.Count,cold_ms=cold.Elapsed.TotalMilliseconds,p50_ms=sorted[1499],p95_ms=sorted[2849],p99_ms=sorted[2969],max_ms=sorted[^1],warm_p95_under_5ms=sorted[2849]<5,raw_ms=values}));
