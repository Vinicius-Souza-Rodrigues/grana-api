# Grana API

API REST para controle financeiro pessoal, feita com .NET 10. Ela cuida de contas, categorias, lançamentos, transferências, orçamento mensal e resumo do mês.

O objetivo do projeto é praticar regras de negócio bem feitas. Quem decide se algo é válido é o domínio. A API só devolve a resposta HTTP certa.

## Tecnologias

- C# e .NET 10 (ASP.NET Core)
- xUnit e Moq
- Entity Framework Core e PostgreSQL
- Docker
- JWT
- GitHub Actions
- OpenAPI e Scalar

---

## O que a API faz

- **Usuários:** cadastro com nome, e-mail único e senha guardada só como hash, e login que devolve um token JWT válido por 15 minutos e um refresh token válido por 7 dias. Todas as rotas, menos registro, login, refresh, logout, `/health` e a documentação, exigem o token no cabeçalho `Authorization: Bearer`.
- **Refresh token:** `POST /api/auth/refresh` troca o refresh token por um JWT e um refresh token novos, e o usado deixa de valer. O banco guarda só o hash SHA-256. Se um refresh token já usado aparecer de novo, todos os refresh tokens do usuário são revogados. `POST /api/auth/logout` revoga o refresh token.
- **Contas:** corrente, poupança ou carteira, com saldo inicial.
- **Categorias:** de receita ou de despesa, com orçamento mensal opcional.
- **Lançamentos:** entradas e saídas que atualizam o saldo da conta.
- **Transferências:** dinheiro de uma conta para outra. O cabeçalho opcional `Idempotency-Key` evita que um clique duplo transfira duas vezes: repetir a mesma chave com os mesmos dados devolve a transferência já feita, e com dados diferentes a API responde 422.
- **Lançamentos recorrentes:** um lançamento que se repete todo mês, como o aluguel no dia 5. Um `BackgroundService` gera os lançamentos vencidos, inclusive os meses atrasados de quando a API estava desligada, e nunca gera o mesmo mês duas vezes. Dia 31 vira o último dia em meses mais curtos.
- **Orçamento, resumo mensal e extrato:** quanto foi gasto, o saldo do mês e as movimentações de cada conta.
- **Extrato em CSV:** o extrato de uma conta exportado em CSV, com os mesmos filtros de período, pronto para abrir no Excel em português.
- **Limite de tentativas:** login com no máximo 5 tentativas por minuto para cada IP + e-mail, e registro com 5 por minuto por IP, usando o rate limiting nativo do ASP.NET Core. Passou disso, a API responde 429 com o cabeçalho `Retry-After`.
- **Health check:** `GET /health` responde 200 `Healthy` com o banco no ar e 503 `Unhealthy` quando não consegue conectar.

Alguns exemplos de regras:

- Uma despesa não pode deixar o saldo negativo.
- Só dá para desativar uma conta com saldo zero.
- Numa transferência, a saída e a entrada acontecem juntas. Se uma falhar, nenhuma é feita.
- Se mais de uma regra for quebrada, a API devolve todos os erros de uma vez.

```json
{
  "codigo": 400,
  "mensagem": "Não foi possível concluir a operação.",
  "erros": [
    "Saldo insuficiente na conta de origem.",
    "A conta de destino está desativada."
  ]
}
```

---

## Arquitetura

O projeto é dividido em camadas, e todas dependem do domínio, nunca o contrário.

```mermaid
flowchart LR
    Api[Grana.Api<br/>controllers, HTTP] --> Application[Grana.Application<br/>services, DTOs]
    Infrastructure[Grana.Infrastructure<br/>repositórios] --> Application
    Application --> Domain[Grana.Domain<br/>entidades, regras]
```

- **Domain:** entidades e regras de negócio. Não depende de nada.
- **Application:** casos de uso. Busca os dados, chama o domínio e salva.
- **Infrastructure:** acesso aos dados com EF Core e PostgreSQL.
- **Api:** recebe a requisição e devolve a resposta HTTP. É a única camada que conhece HTTP.

---

## Decisões técnicas

- **Notification pattern em vez de exceções para validação.** Dado inválido é algo esperado, então as entidades guardam os erros e a API devolve todos juntos. Exceção fica só para o que é inesperado e vira erro 500.
- **`decimal` para dinheiro.** O `double` erra centavos (`0.1 + 0.2` não dá exatamente `0.3`).
- **Entidades protegidas.** O saldo só muda pelos métodos `Creditar` e `Debitar`, que aplicam as regras. Assim, uma conta nunca fica com dados inválidos.
- **DTOs na entrada e na saída.** A API não expõe as entidades do domínio.
- **Erros inesperados tratados em um lugar só**, com um `IExceptionHandler` que grava o detalhe no log.
- **Unit of Work para salvar.** Os services alteram as entidades e chamam `Salvar` uma vez no fim. Uma transferência grava as duas contas e o registro num único `SaveChanges`, então ou tudo é salvo ou nada é. Se o domínio devolver erro, nada é salvo.
- **Concorrência otimista na conta.** A `Conta` tem uma coluna `versao` que muda a cada alteração salva. Se duas operações carregam a mesma conta e as duas tentam salvar, só a primeira passa. A outra recebe 409 e nada dela é gravado, então dois débitos simultâneos não deixam o saldo negativo.
- **Senha só como hash.** O domínio valida a senha e recebe o hash pronto, sem conhecer o algoritmo. O hash é gerado pelo `PasswordHasher<T>` do ASP.NET Core Identity (PBKDF2 com salt), e a senha nunca aparece na resposta nem no banco.
- **Rotas protegidas por padrão.** A autorização tem uma política padrão que exige usuário autenticado, então todo endpoint novo já nasce protegido. As rotas públicas são marcadas uma a uma com `AllowAnonymous`. Senha errada e e-mail inexistente devolvem a mesma mensagem, e a senha é verificada nos dois casos, para não revelar quais e-mails estão cadastrados.
- **Índices no banco.** Conta ativa com nome único, categoria única por tipo e nome, e índice na data dos lançamentos. Os services já validam isso, mas o banco garante a regra mesmo com requisições simultâneas.

---

## Rodando com Docker

Só precisa do [Docker](https://www.docker.com/). Não precisa do .NET instalado.

```bash
git clone https://github.com/Vinicius-Souza-Rodrigues/grana-api.git
cd grana-api
cp .env.example .env
docker compose up
```

O compose sobe três serviços em ordem:

1. `db`: PostgreSQL 17, exposto na porta 5433 do host para não conflitar com um Postgres local.
2. `migrations`: espera o banco ficar saudável, aplica as migrations com um bundle do EF Core e termina.
3. `api`: só sobe depois que as migrations terminam. Fica em `http://localhost:8080`, e o healthcheck do compose usa o `/health`.

Com tudo no ar, a documentação interativa fica em `http://localhost:8080/scalar`.

As credenciais do banco e a chave de assinatura do JWT (`JWT_CHAVE`, com pelo menos 32 caracteres) ficam no `.env`, que não é commitado. O `.env.example` traz os nomes das variáveis. Troque a senha e a chave antes de usar.

Para derrubar tudo, use `docker compose down`. Para apagar também os dados, use `docker compose down -v`.

---

## Como rodar

Precisa do [.NET SDK 10](https://dotnet.microsoft.com/download) e do [Docker](https://www.docker.com/) para subir o PostgreSQL.

```bash
git clone https://github.com/Vinicius-Souza-Rodrigues/grana-api.git
cd grana-api
```

### 1. Subir o banco

```bash
docker run --name grana-postgres -e POSTGRES_USER=grana -e POSTGRES_PASSWORD=grana -e POSTGRES_DB=grana -p 5432:5432 -d postgres:17
```

Depois disso, `docker start grana-postgres` liga o banco de novo e `docker stop grana-postgres` desliga.

### 2. Configurar a connection string e a chave do JWT

A connection string e a chave de assinatura do JWT não ficam no repositório. Em desenvolvimento elas vêm do user-secrets:

```bash
dotnet user-secrets set "ConnectionStrings:Grana" "Host=localhost;Port=5432;Database=grana;Username=grana;Password=grana" --project src/Grana.Api
dotnet user-secrets set "Jwt:Chave" "uma-chave-sua-com-pelo-menos-32-caracteres" --project src/Grana.Api
```

A API não sobe sem a chave ou com uma chave de menos de 32 caracteres.

### 3. Criar as tabelas e rodar

```bash
dotnet tool restore
dotnet ef database update --project src/Grana.Infrastructure --startup-project src/Grana.Api
dotnet run --project src/Grana.Api
```

O `dotnet tool restore` instala o `dotnet-ef` na versão do projeto. As migrations ficam em `src/Grana.Infrastructure/Migrations`.

### Dados de demonstração (opcional)

Para começar com dados prontos, rode a API com o seed ligado:

```bash
dotnet run --project src/Grana.Api -- --SeedDemo=true
```

O seed cria o usuário demo e, para ele, 3 contas (Nubank, Inter e Carteira), 6 categorias com orçamento, lançamentos do mês anterior e do mês atual e duas transferências. Assim o resumo, o orçamento e o extrato já mostram números de verdade. O seed só roda em Development e só quando o usuário demo ainda não existe, então ligar de novo não duplica nada. Também dá para deixar `"SeedDemo": true` no `appsettings.Development.json`.

Para ver os dados, faça login com o usuário demo e use o token nas requisições:

| E-mail | Senha |
|---|---|
| `demo@grana.app` | `demo1234` |

Cada usuário só enxerga os próprios dados, então quem se registra com outro e-mail começa com tudo vazio.

### Testando os endpoints

O arquivo `src/Grana.Api/Grana.Api.http` tem uma requisição para cada endpoint e roda no Visual Studio, no Rider ou no VS Code com a extensão REST Client. As requisições são encadeadas: as primeiras registram um usuário e fazem login, e o token vai no cabeçalho de todas as outras. Depois vêm contas, categorias, um lançamento e uma transferência, e as seguintes usam os ids dessas respostas. É só executar de cima para baixo. Os dados ficam com o usuário registrado no arquivo, separados dos do usuário demo. Para rodar o arquivo de novo, limpe o banco ou troque os nomes, porque o mesmo usuário não pode ter duas contas ou duas categorias com o mesmo nome.

### Documentação

Com a API rodando, a documentação interativa fica em `http://localhost:5180/scalar`, e o documento OpenAPI em `http://localhost:5180/openapi/v1.json`. Cada endpoint traz um exemplo de requisição, exemplos de resposta para cada código possível (200, 201, 204, 400, 401, 404, 409, 422 e 429) e o esquema Bearer nas rotas protegidas. Para testar pelo Scalar, faça login, copie o `token` da resposta e cole em Authentication.

### Testes

```bash
dotnet test
```

São dois projetos de teste:

- `tests/Grana.Tests`: testes de unidade e de controller com o provider em memória do EF Core. Não precisam de banco.
- `tests/Grana.IntegrationTests`: testes ponta a ponta com `WebApplicationFactory` contra um PostgreSQL real, que o Testcontainers sobe num container. Cobrem o fluxo completo até o extrato, a atomicidade da transferência e a concorrência na conta. Precisam do Docker rodando, e o Respawn limpa o banco antes de cada teste.

Para rodar só os testes de unidade, sem Docker:

```bash
dotnet test tests/Grana.Tests
```

---

## Roadmap

- [x] Estrutura em camadas, Notification e tratamento de erros
- [x] Contas, categorias, lançamentos e transferências
- [x] Orçamento, resumo mensal e extrato
- [x] Banco de dados com EF Core e PostgreSQL
- [x] Docker, documentação com Scalar e CI com GitHub Actions
- [x] Autenticação com JWT
- [x] Lançamentos recorrentes com `BackgroundService`
- [x] Exportação do extrato em CSV
- [x] Rate limiting no login e no registro
- [x] Refresh token com rotação e logout
- [x] Idempotência em transferências

---

## Sobre o desenvolvimento


Se quiser ver como eu trabalho usando IA, com Agentes e Skills, dá uma olhada no projeto 

---

## Autor

Vinicius Souza Rodrigues

[GitHub](https://github.com/Vinicius-Souza-Rodrigues/grana-api.git) · [LinkedIn](https://www.linkedin.com/in/SEU-PERFIL)
