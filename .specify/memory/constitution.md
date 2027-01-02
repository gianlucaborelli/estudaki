# EstudaKi Constitution

## Core Principles

> Cada princípio indica seu escopo: **(Backend)**, **(Frontend)**, **(Backoffice)** ou, quando
> não marcado, **global** — vale para todas as aplicações. Regras de stack específicas de cada
> aplicação ficam em "Stack e Restrições Técnicas".

### I. Monólito Modular com Fronteiras Rígidas (Backend)

O backend é um monólito modular. Cada módulo (`Questions`, `Identity`, `AI`, `Analytics`,
`Comunications` e futuros) é uma unidade isolada de negócio.

- Um projeto de um módulo MUST NOT referenciar projetos de outro módulo.
- A integração entre módulos MUST ocorrer por eventos publicados no `IMessageBus` ou por
  contratos neutros em `Estudaki.Commons.*`.
- Cada módulo MUST possuir seu próprio `DbContext`/coleções e suas próprias migrations;
  um módulo MUST NOT ler ou escrever tabelas/coleções de outro.
- Apenas os projetos de composição (`Estudaki.Api`, `Estudaki.Infrastructure.Crosscutting`)
  MAY referenciar vários módulos, exclusivamente para registro de DI e hospedagem.

**Racional**: fronteiras rígidas mantêm os módulos substituíveis e permitem extrair um módulo
para um serviço próprio no futuro sem reescrever o domínio.

### II. Arquitetura em Camadas, DDD e CQRS (Backend)

Cada módulo segue as camadas `Domain` → `Application` → `Infrastructure`/`Adapter`.

- `Domain` MUST NOT depender de EF Core, MongoDB, RabbitMQ, HTTP ou qualquer infraestrutura;
  contém entidades, value objects, eventos de domínio e interfaces de repositório.
- Toda operação de escrita MUST ser um `ICommand` com seu `ICommandHandler`; toda leitura
  MUST ser um `IQuery` com seu `IQueryHandler`, despachados pelos dispatchers de
  `Estudaki.Commons.Core.CQRS`.
- Entradas de commands MUST ser validadas (FluentValidation) antes de alterar estado.
- Controllers MUST ser finos: traduzem HTTP ↔ command/query e não contêm regra de negócio.
- Integrações externas (IA, IndexNow, storage, e-mail) MUST ficar atrás de uma interface
  definida na `Application`/`Domain` e implementada em um projeto `Adapter`.

**Racional**: regras de negócio testáveis sem infraestrutura e um padrão único que qualquer
pessoa (ou agente) reconhece em qualquer módulo.

### III. Comunicação Assíncrona Confiável (Backend)

- Eventos de integração MUST ser publicados via `IMessageBus`
  (`Estudaki.Infrastructure.Messaging`); módulos MUST NOT usar `RabbitMQ.Client`/EasyNetQ
  diretamente.
- Consumidores MUST ser idempotentes: reprocessar a mesma mensagem não pode duplicar efeitos.
- Todo consumidor (receiver) de mensageria MUST ser um `BackgroundService` próprio,
  registrado com `AddHostedService` e iniciado junto com a aplicação. Assinaturas MUST NOT
  ser feitas em controllers, handlers, construtores ou fora de um `BackgroundService`.
- A assinatura MUST acontecer em `ExecuteAsync` e MUST NOT bloquear a inicialização da API:
  se o broker estiver indisponível, o serviço registra o erro e tenta de novo
  periodicamente, sem derrubar nem travar a aplicação.
- Cada mensagem MUST ser processada em um escopo de DI próprio (`IServiceScopeFactory`),
  despachando um command pelo `ICommandDispatcher`; a regra de negócio fica no handler, não
  no `BackgroundService`.
- Toda operação que combine persistência e publicação sem transação MUST documentar o
  comportamento em falha parcial e oferecer um caminho de reexecução (ex.: reenviar a
  publicação pelo backoffice).
- Chamadas a serviços externos MUST ter timeout e política de resiliência explícita (Polly)
  ou justificar a ausência de retentativa.

**Racional**: falhas parciais são inevitáveis em fluxos distribuídos; idempotência e
reexecução manual tornam essas falhas recuperáveis sem intervenção no banco.

### IV. Testes Pragmáticos

- Regras de domínio (entidades, value objects, invariantes) MUST ter testes unitários.
- Command handlers que alteram estado e consumidores de eventos MUST ter testes cobrindo
  caminho feliz e principais falhas.
- Integrações externas (adapters) MUST ter testes com o cliente externo simulado,
  verificando o mapeamento de respostas (ex.: 200 vs 202 vs erro do IndexNow).
- Correções de bug SHOULD incluir um teste que reproduz o defeito.
- Componentes de UI (Frontend/Backoffice) SHOULD ter testes quando contiverem lógica além
  de apresentação; testes puramente visuais são opcionais.
- Testes do backend usam xUnit em `Backend/src/Tests/`; o Backoffice usa Vitest.

**Racional**: concentrar o esforço de testes onde o risco de regressão e o custo de um erro
são maiores, sem burocracia em código de apresentação.

### V. Conteúdo Público e SEO em Primeiro Lugar (Frontend)

O Frontend público (SvelteKit) existe para ser encontrado por estudantes via mecanismos de
busca.

- Páginas públicas de conteúdo (questões, listagens, páginas institucionais) MUST ser
  renderizadas no servidor (SSR) com `title`, `meta description` e URLs canônicas estáveis.
- URLs públicas já indexadas MUST NOT mudar sem redirecionamento permanente (301).
- O `sitemap.xml` MUST refletir o conteúdo publicado; publicações MUST notificar o IndexNow.
- Todo HTML vindo de usuários/backoffice MUST ser sanitizado (`sanitize-html`) antes de ser
  renderizado; fórmulas são renderizadas com KaTeX.
- Conteúdo não publicado MUST NOT ser acessível nem listado no Frontend público.

**Racional**: tráfego orgânico é o principal canal de aquisição; quebrar SSR, URLs ou
sanitização afeta diretamente o produto e a segurança.

### VI. Segurança e Configuração

- Segredos (connection strings, chaves de API, chaves JWT) MUST NOT ser commitados; vêm de
  user-secrets em desenvolvimento e de variáveis de ambiente/secrets em produção.
- Endpoints do backoffice MUST exigir autenticação JWT e autorização adequada; endpoints
  públicos MUST expor apenas dados publicados.
- A API é interna ao container (loopback); somente Frontend e Backoffice são expostos.
- Uploads MUST validar tipo e tamanho de arquivo antes do armazenamento.

**Racional**: a aplicação é implantada automaticamente a cada push na `main`; um segredo
vazado ou um endpoint aberto chega à produção imediatamente.

### VII. Observabilidade

- Toda a telemetria MUST passar por `Estudaki.Infrastructure.Observability`
  (OpenTelemetry: logs, traces e métricas).
- Logs MUST ser estruturados (templates com parâmetros nomeados, nunca concatenação) e
  MUST NOT conter segredos, tokens ou dados pessoais sensíveis.
- Fluxos assíncronos (publicação → mensageria → worker → integração externa) MUST propagar
  contexto de trace/correlação ponta a ponta.
- Falhas em integrações externas MUST ser registradas com a resposta recebida e o
  identificador da entidade afetada.

**Racional**: sem observabilidade, falhas silenciosas em workers e integrações (como
respostas 202 do IndexNow) passam despercebidas.

### VIII. Simplicidade (YAGNI)

- Implemente apenas o que a especificação atual exige; abstrações para requisitos
  hipotéticos MUST NOT ser criadas.
- Novos projetos, módulos, bancos, filas ou dependências externas MUST ser justificados no
  plano da feature (seção de Complexity Tracking).
- Prefira os padrões e bibliotecas já presentes no repositório antes de introduzir novos.
- Toda biblioteca nova (pacote NuGet ou npm, inclusive de desenvolvimento e de testes) MUST
  ser proposta à pessoa responsável, com a justificativa, as alternativas sem dependência e
  o impacto (licença, tamanho, dependências transitivas), e MUST ser instalada somente após
  aprovação explícita. Agentes de IA MUST NOT instalar bibliotecas por conta própria, nem
  quando a instalação parecer a solução óbvia. Atualizar a versão de uma biblioteca já
  presente segue as regras de versão de "Stack e Restrições Técnicas".

**Racional**: o projeto é mantido por uma equipe pequena; cada peça nova é custo permanente
de manutenção, deploy e aprendizado.

### IX. Idioma: Código em Inglês, Textos ao Usuário Localizados

**Código e mensagens internas (global)**

- Nomes de arquivos, pastas de código, projetos, namespaces, classes, interfaces, métodos,
  funções, variáveis, componentes e demais identificadores MUST ser em inglês.
- Mensagens de log e de exceção internas MUST ser em inglês.
- Exceções a esta regra: textos exibidos ao usuário final (ver abaixo), conteúdo de domínio
  (questões, editais, nomes de bancas) e documentação/commits, que seguem em português.

**Erros da API (Backend)**

- Os textos de erro e de validação destinados ao usuário MUST ser localizados no backend, a
  partir de recursos de localização; MUST NOT ficar fixos em handlers, validators ou
  controllers.
- `pt-BR` é o idioma padrão e o fallback; todo `code` MUST ter texto em `pt-BR`.

**Tratamento de erros (Frontend e Backoffice)**

- Cada aplicação MUST ter um handler central de erros, que exibe `detail` e `errors` do
  Problem Details (ver "Erros da API" em Stack e Restrições Técnicas). As aplicações
  MUST NOT manter dicionários próprios de tradução dos erros da API.
- A lógica que depende do tipo de erro MUST usar o `code`, nunca o texto da mensagem.
- Sem um Problem Details válido (falha de rede, proxy), a aplicação MUST exibir uma mensagem
  genérica própria; o erro original MAY ser registrado em log, mas MUST NOT aparecer na
  interface.

**Textos de interface (Frontend e Backoffice)**

- Os textos de interface (rótulos, botões, validação de formulário, mensagens de sucesso)
  pertencem ao cliente e MUST NOT vir da API. O idioma padrão é `pt-BR`.
- A interface do Frontend em outros idiomas MUST usar i18n no próprio cliente. Até a adoção
  do i18n, os textos MAY ficar direto no código, em português.
- O Backoffice é mantido somente em português.
- As aplicações MUST enviar no `Accept-Language` o idioma ativo da interface.

**Idioma do conteúdo (global)**

- O idioma do conteúdo (provas, questões) MUST ser independente do idioma da interface.

**Migração (emenda 2.0.0)**: a issue #3 localiza os erros na API, adapta os handlers do
Frontend e do Backoffice e remove os dicionários de tradução do `ApiErrorService`. Até lá, as
mensagens fixas em inglês na API e a tradução nos clientes são dívida registrada.

**Racional**: inglês no código mantém consistência com o ecossistema (.NET, TypeScript,
bibliotecas) e com a stack. Localizar os erros na origem dá ao servidor o controle do que é
enviado, evita dicionários duplicados nos clientes e prepara o produto para outros idiomas;
cada lado traduz apenas os textos que ele mesmo cria.

### X. Interface Calma e Consistente (Frontend)

O Frontend público é um ambiente de estudo: a interface existe para manter a atenção no
conteúdo, não para disputá-la.

- Toda interface do Frontend MUST seguir `Frontend/docs/design-system.md`: tokens de
  `src/routes/layout.css`, regra de cor 60-30-10 nos componentes (fundos e superfícies
  neutros), escala de tipografia e de raios, estados de carregamento/vazio/erro, temas claro
  e escuro e acessibilidade WCAG 2.2 AA.
- Mudanças visuais no Frontend MUST passar pelo ciclo: design no Penpot (time Estudaki:
  biblioteca "EstudaKi — Design System", arquivo "EstudaKi — Site" com o site da `main` e uma
  cópia do Site por issue) com `/speckit-design` → aprovação do usuário → implementação
  seguindo os boards aprovados → validação com `/speckit-design-validate` → promoção da cópia
  para o "EstudaKi — Site" depois do merge. O ciclo é registrado em
  `specs/<feature>/design.md`.
- O board aprovado é a referência visual do código; divergências necessárias MUST ser
  registradas na seção "Desvios" do `design.md`, nunca silenciosas.
- Um PR com mudança visual no Frontend MUST ter o `design.md` da feature (ou de
  `specs/adhoc/<branch>/` em ajustes avulsos) com status `Validado`, `Promovido` ou
  `Dispensado` (feature que toca o Frontend sem mudar a interface).

**Racional**: estudantes precisam de foco; uma interface agressiva ou inconsistente
dispersa a atenção. Desenhar e aprovar antes de codificar evita retrabalho e mantém o site
coerente entre features.

## Stack e Restrições Técnicas

A stack abaixo é a padrão. Trocar uma tecnologia listada (ou adicionar uma nova da mesma
categoria) MUST passar por emenda desta constituição (MINOR). Atualizar versões dentro da
mesma major é livre; subir de major MUST ser registrado no plano da feature.

### Backend

- **Runtime**: .NET 10 (`net10.0`), ASP.NET Core Web API; solução `Backend/src/EstudaKi.slnx`.
- **Persistência**: PostgreSQL via EF Core (Npgsql) para dados relacionais e MongoDB para
  documentos.
  - `DbContext` MUST ser registrado com `AddDbContext` (tempo de vida scoped) e injetado
    diretamente. `AddDbContextFactory`/`IDbContextFactory<T>` MUST NOT ser usados; os usos
    existentes são dívida e MUST ser trocados por `AddDbContext`.
  - Migrations MUST ser geradas por `DbContext` de módulo e MUST ser criadas, corrigidas e
    removidas exclusivamente pela ferramenta do EF (`dotnet ef migrations add`,
    `dotnet ef migrations remove` e afins). Os arquivos de migration, `*.Designer.cs` e
    `ModelSnapshot` MUST NOT ser editados à mão; para corrigir uma migration ainda não
    aplicada em produção, remova-a com `dotnet ef migrations remove` e gere de novo.
  - Agentes de IA MUST NOT aplicar migrations em bancos do projeto (desenvolvimento,
    homologação ou produção), seja por `dotnet ef database update`, `Database.Migrate()` ou
    SQL direto. A aplicação é manual, a partir de um script SQL idempotente gerado por
    `dotnet ef migrations script --idempotent` e salvo em `Backend/docs/<NNN>-<descricao>/`
    (ver "Documentação da Feature").
  - Exceção: para validar consultas e migrations, um agente MAY aplicá-las em um banco
    efêmero criado por ele mesmo, local e descartado ao final, informando isso no relatório.
- **Mensageria**: RabbitMQ via `RabbitMQ.Client`, encapsulado em
  `Estudaki.Infrastructure.Messaging`.
- **Validação e resiliência**: FluentValidation e Polly.
- **Workers**: rodam hospedados no mesmo processo da API (`*.WorkerService`), registrados
  pelo projeto de composição. Cada consumidor de mensageria é um `BackgroundService` do
  projeto `*.WorkerService` do seu módulo (ver Princípio III).
- **Estrutura de módulo**: `Estudaki.Modules.<Módulo>.{Domain,Application,Infrastructure,Adapter[.<Integração>],WorkerService}`;
  testes em `Backend/src/Tests/Estudaki.Modules.<Módulo>.<Assunto>.Tests`.
- **Solução**: todo projeto do backend (classlib, API, worker ou testes) MUST estar
  registrado em `Backend/src/EstudaKi.slnx`, na pasta de solução correspondente
  (`/Core/`, `/Infrastructure/`, `/Modules/<Módulo>/`, `/Tests/`, `/Web/`).
  - O registro SHOULD ser feito pela CLI, ex.:
    `dotnet sln Backend/src/EstudaKi.slnx add <caminho>.csproj --solution-folder <Pasta>`.
  - Agentes de IA MUST NOT editar o texto do `.slnx` diretamente nem inferir sua estrutura;
    devem executar o comando da CLI ou indicá-lo para a pessoa executar.
- **Erros da API (Problem Details — RFC 9457)**: toda resposta de erro (4xx/5xx) MUST seguir
  o padrão Problem Details, com `Content-Type: application/problem+json`.
  - Campos padrão `type`, `title`, `status`, `detail` e `instance`. O `title` MUST ser em
    inglês e estável por `code`; o `detail` MUST ser localizado e próprio para exibição ao
    usuário.
  - O idioma MUST ser negociado pelo `Accept-Language`, com fallback para `pt-BR`, e informado
    no header `Content-Language`.
  - Extensão `code` MUST estar presente: identificador estável e legível do erro
    (ex.: `question.not_found`, `public_notice.already_published`); mudar um `code`
    existente é quebra de contrato com Frontend e Backoffice.
  - Extensão `traceId` MUST estar presente para correlação com a observabilidade.
  - Erros de validação MUST usar o formato de validação (`errors` por campo, com mensagens
    localizadas), com `code` = `validation.failed`.
  - Exceções não tratadas MUST virar `500` com `detail` genérico localizado; stack trace e
    detalhes internos MUST NOT ser expostos fora do ambiente de desenvolvimento.
  - A geração MUST ser centralizada (`AddProblemDetails` + exception handler/middleware no
    projeto de composição); controllers e handlers MUST NOT montar respostas de erro ad hoc.
  - **Status**: ainda não implementado; até a adoção, endpoints novos ou alterados MUST
    já seguir este formato.

### Frontend (site público)

- **Stack**: SvelteKit 2 + Svelte 5, TypeScript, Tailwind CSS 4, Flowbite Svelte,
  `adapter-node`.
- Componentes MUST usar a sintaxe de runes do Svelte 5 (`$state`, `$props`, `$derived`);
  a sintaxe legada (`export let`, stores para estado local) MUST NOT ser introduzida.
- Chamadas à API MUST acontecer no servidor (`+page.server.ts`, `+server.ts`, `lib/server`
  ou services que usam `$env/static/private`); o navegador MUST NOT chamar a API diretamente.
- Código MUST passar em `npm run check` e `npm run lint` (Prettier + ESLint).

### Backoffice (painel administrativo)

- **Stack**: Angular 22 (standalone components), Angular Material/CDK, SSR com
  `@angular/ssr`, Quill para edição de conteúdo, Vitest para testes, ESLint
  (`angular-eslint`) e Prettier.
- Organização MUST seguir `core/` (guards, interceptors, serviços globais), `shared/`
  (componentes, pipes, models reutilizáveis) e `modules/<feature>/{models,services,views}`.
- `NgModule` MUST NOT ser introduzido.
- Estado local de componentes novos ou alterados MUST usar signals (`signal`, `computed`,
  `input`, `output`). Componentes existentes migram quando seu estado ou sua lógica forem
  modificados, sem migração em massa; ajustes mecânicos (formatação, lint) não exigem
  migração.
- Código MUST passar em `npm run lint` (Prettier + ESLint).
- Acesso à API MUST passar por services do módulo; autenticação via interceptor e rotas
  protegidas por guards.

### Implantação

- As três aplicações são publicadas em **uma única imagem Docker** (`Dockerfile` na raiz):
  a API escuta apenas em loopback (`127.0.0.1:8080`) e Frontend/Backoffice a acessam
  internamente.
- Todo push na `main` dispara o build, a publicação no GHCR e o deploy via SSH
  (`.github/workflows/deploy.yml`); portanto a `main` MUST estar sempre implantável.
- Configuração de runtime MUST vir de variáveis de ambiente; valores embutidos em build
  (ex.: `API_URL` do SvelteKit) MUST ser documentados no `Dockerfile`.

## Fluxo de Desenvolvimento

### Branches e Commits

- Trabalho MUST ser feito em branches a partir da `main`: `feat/<descricao>`,
  `fix/<descricao>`, `refact/<descricao>` ou `hotfix/<descricao>`; integração via Pull
  Request. Commits diretos na `main` MUST NOT ocorrer, exceto `hotfix` com produção afetada.
- Quando o trabalho tem issue no GitHub, o número MUST vir logo após o prefixo:
  `feat/<issue>-<descricao>` (ex.: `feat/42-traducao-de-erros`).
- Mensagens de commit MUST seguir Conventional Commits em português:
  `<tipo>(<escopo opcional>): <descrição no imperativo>`.
  Tipos aceitos: `feat`, `fix`, `refact`, `hotfix`, `docs`, `test`, `chore`.
  O escopo SHOULD ser o módulo ou aplicação afetada (ex.: `feat(analytics):`,
  `fix(front):`, `refact(Messaging):`).
- Cada commit SHOULD conter uma mudança coesa; mudanças de schema MUST vir no mesmo commit
  que a migration correspondente.

### Fluxo Spec Kit

- Features que alterem mais de uma aplicação, criem endpoints, eventos, entidades ou
  integrações externas MUST seguir `/speckit-specify` → `/speckit-plan` →
  `/speckit-tasks` → `/speckit-implement`.
- Quando a feature tiver escopo visual no Frontend, `/speckit-design` MUST rodar após
  `/speckit-plan` (com aprovação do usuário antes do implement) e `/speckit-design-validate`
  após `/speckit-implement` (ver princípio X). Os hooks de `.specify/extensions.yml` disparam
  essas etapas.
- Correções de bug, ajustes visuais e refatorações locais MAY dispensar o fluxo completo.
  Ajustes visuais no Frontend continuam sujeitos ao ciclo de design do princípio X, com
  registro em `specs/adhoc/<branch>/design.md`.
- Todo `plan.md` MUST conter um *Constitution Check* listando os princípios afetados e
  justificar qualquer violação na seção de Complexity Tracking.

### Issues do GitHub como Backlog

- As GitHub Issues são o backlog oficial do projeto. Toda feature que siga o fluxo Spec Kit
  MUST nascer de uma issue, criada com o template de feature
  (`.github/ISSUE_TEMPLATE/feature.yml`).
- `/speckit-specify` MUST receber a issue como entrada (`#<número>` ou URL) e usar seu
  conteúdo (título, descrição, critérios de aceite e comentários) como fonte da spec.
- O **ID da feature** é o número da sua issue no GitHub. Toda pasta associada à feature
  MUST usar esse número com 3 dígitos seguido da descrição, `<NNN>-<descricao>`
  (ex.: issue 42 → `042-traducao-de-erros`), tanto em `specs/` quanto em `Backend/docs/`.
- A pasta da spec MUST ser `specs/<NNN>-<descricao>` e o `spec.md` MUST referenciar a issue.
- O status da issue MUST ser mantido pelas labels `status:backlog` → `status:spec` →
  `status:in-progress` → `status:review`; a issue é fechada pelo merge do PR.
- O PR MUST conter `Closes #<número>` na descrição.
- Decisões relevantes tomadas durante spec/plan que alterem o escopo da issue SHOULD ser
  registradas como comentário na própria issue.

### Documentação da Feature

Toda feature que altere o backend MUST ter a pasta `Backend/docs/<NNN>-<descricao>/` (mesmo
ID da issue e da spec), mantida no mesmo PR, contendo:

- `README.md` com: resumo da feature; como usar (endpoints, telas, fluxos e comportamento em
  falha); e as variáveis de ambiente/configurações necessárias para executar, indicando quais
  são obrigatórias, valores de exemplo sem segredos reais e onde configurá-las.
- Quando houver migrations, o script SQL idempotente de cada `DbContext` afetado
  (`<Contexto>.sql`, gerado por `dotnet ef migrations script --idempotent`), com a ordem de
  aplicação e o aviso de qualquer passo destrutivo no `README.md`.

### Portões de Qualidade (antes do merge na `main`)

Como todo push na `main` é implantado automaticamente, os itens abaixo MUST ser verificados
antes do merge. O CI (`.github/workflows/deploy.yml`) executa os portões em todo Pull
Request; o deploy só ocorre se todos passarem:

1. **Backend**: `dotnet build Backend/src/EstudaKi.slnx` sem erros e `dotnet test` passando.
2. **Frontend**: `npm run check`, `npm run lint` e `npm run build` passando.
3. **Backoffice**: `npm run lint`, `npm test` e `npm run build` passando.
4. **Migrations**: geradas pelo `dotnet ef`, aplicáveis a partir do estado atual de produção,
   sem perda de dados não planejada, e com o script SQL idempotente em
   `Backend/docs/<NNN>-<descricao>/`; migrations destrutivas MUST ser destacadas no PR.
5. **Documentação**: `Backend/docs/<NNN>-<descricao>/README.md` atualizado (ver
   "Documentação da Feature"); novas variáveis de configuração, filas/eventos e
   comportamentos não transacionais MUST também constar no `Backend/readme.md` (ou README
   da aplicação).
6. **Dependências**: nenhuma biblioteca nova sem aprovação explícita registrada no PR.

### Revisão

- Todo PR MUST descrever o que muda, como foi testado e quais princípios desta constituição
  são impactados.
- A revisão (humana ou assistida por IA) MUST verificar conformidade com os princípios;
  violações sem justificativa registrada bloqueiam o merge.

## Governance

### Precedência

- Esta constituição prevalece sobre qualquer outra prática, README, `CLAUDE.md` ou guia de
  agente. Em caso de conflito, vale a constituição, e o documento divergente MUST ser
  corrigido.
- Guias operacionais (comandos, estrutura de pastas, convenções do dia a dia) ficam em
  `CLAUDE.md` e nos READMEs de cada aplicação e MUST NOT contradizer estes princípios.

### Emendas

- Emendas MUST ser feitas via Pull Request usando `/speckit-constitution`, com o Sync Impact
  Report revisado antes do merge (e removido do arquivo no commit final).
- Uma emenda que torne código existente não conforme MUST incluir um plano de migração:
  o que muda, o que fica como dívida registrada e quando será tratado.
- Código anterior a uma regra não precisa ser corrigido imediatamente, mas MUST ser trazido
  à conformidade quando for modificado ("deixe melhor do que encontrou").

### Versionamento

A versão segue versionamento semântico:

- **MAJOR**: remoção ou redefinição incompatível de um princípio ou regra de governança.
- **MINOR**: novo princípio ou seção, ampliação material de uma regra ou troca de tecnologia
  da stack padrão.
- **PATCH**: esclarecimentos, redação, correções de digitação, sem mudança semântica.

### Conformidade

- `/speckit-plan` MUST executar o *Constitution Check*; `/speckit-analyze` MUST tratar
  violações de princípios como achados críticos.
- Toda revisão de PR MUST verificar conformidade (ver "Revisão").
- A constituição SHOULD ser revisada a cada trimestre, ou quando uma nova aplicação, módulo
  ou tecnologia for adicionada, para confirmar que as regras ainda refletem o projeto.

**Version**: 2.0.0 | **Ratified**: 2026-12-16 | **Last Amended**: 2027-01-02
