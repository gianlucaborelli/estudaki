dotnet ef database update -c AnalyticsDbContext -p ..\..\Modules\Analytics\Estudaki.Modules.Analytics.Infrastructure\Estudaki.Modules.Analytics.Infrastructure.csproj -s .\Estudaki.Api.csproj

dotnet ef migrations add InitAnalytics -c AnalyticsDbContext -p ..\..\Modules\Analytics\Estudaki.Modules.Analytics.Infrastructure\Estudaki.Modules.Analytics.Infrastructure.csproj -s .\Estudaki.Api.csproj -o Migrations

## Publicação de questões com IndexNow

O worker de questões é executado junto à API e usa a conexão de mensageria `ConnectionStrings:MessagingConnection`. Configure `IndexNow:ApiKey` e disponibilize o arquivo de verificação dessa chave na raiz do frontend público.

A publicação do edital solicita o envio individual das questões para `https://estudaki.com.br/questions/{id}`. Somente uma resposta HTTP 200 do IndexNow gera o evento que publica a questão; a resposta 202 indica validação pendente e, assim como erros, é registrada sem publicar a questão. A confirmação do envio não garante a indexação pelos mecanismos de busca.

A persistência do edital e o envio dos eventos não são transacionais: uma interrupção pode deixar o edital publicado sem que todas as questões tenham sido encaminhadas. Não há retentativa automática de falhas do IndexNow; a ação no backoffice pode ser usada novamente para solicitar o envio de todas as questões do edital.