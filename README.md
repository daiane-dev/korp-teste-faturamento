# Sistema de Faturamento com Controle de Estoque

Sistema desenvolvido com **Angular e ASP.NET Core** para cadastro de produtos, controle de estoque e processamento de notas fiscais.

A aplicação utiliza arquitetura de microsserviços, separando os domínios de **Estoque** e **Faturamento**, com comunicação através de APIs REST e persistência em bancos SQLite independentes.

Além dos requisitos obrigatórios do desafio, foram implementados os requisitos opcionais de **tratamento de concorrência** e **idempotência**.

---

## Arquitetura

```text
Angular Frontend
      │
      ├──► estoque-service
      │       └── estoque.db
      │
      └──► faturamento-service
                  │
                  ├── faturamento.db
                  │
                  └──► estoque-service
```

- **estoque-service:** cadastro de produtos, consulta e atualização de estoque.
- **faturamento-service:** criação e processamento de notas fiscais e integração com o estoque.
- **frontend:** interface Angular para interação com os dois serviços.

Durante o processamento de uma nota, o `faturamento-service` se comunica via HTTP com o `estoque-service` para validar e atualizar os saldos.

---

## Tecnologias utilizadas

### Backend

- C#
- ASP.NET Core
- Entity Framework Core
- SQLite
- LINQ
- IHttpClientFactory
- OpenAPI

### Frontend

- Angular 21
- TypeScript
- RxJS 7
- Angular HttpClient
- FormsModule
- HTML e CSS

### Comunicação

- REST API
- HTTP
- JSON

---

## Funcionalidades

- Cadastro e consulta de produtos
- Persistência de produtos e notas fiscais
- Criação de notas com múltiplos produtos
- Numeração sequencial automática das notas
- Status `Aberta` e `Fechada`
- Baixa de estoque durante o processamento da nota
- Validação de estoque antes da atualização dos saldos
- Bloqueio do processamento de notas já fechadas
- Tratamento de estoque insuficiente
- Atualização em lote para evitar baixa parcial
- Simulação e tratamento de falhas entre os serviços
- Recuperação após falha do serviço de estoque
- Tratamento de concorrência
- Proteção contra processamento duplicado da mesma nota

---

## Consistência de estoque

Nas notas com múltiplos produtos, todos os itens são validados antes da alteração dos saldos.

Caso um dos produtos não possua estoque suficiente, a operação é recusada e **nenhum dos produtos da nota tem seu estoque alterado**.

Isso evita situações de baixa parcial e mantém a consistência dos dados.

---

## Tratamento de falhas

O projeto permite simular uma falha no serviço de estoque.

Para ativar:

```bash
curl -X POST http://localhost:5127/api/Products/simulate-failure/on
```

Durante a falha:

- a nota permanece `Aberta`;
- o estoque não é alterado;
- o usuário recebe feedback sobre o erro.

Para recuperar o serviço:

```bash
curl -X POST http://localhost:5127/api/Products/simulate-failure/off
```

Após a recuperação, a nota pode ser processada normalmente.

Falhas de comunicação HTTP entre os serviços também são tratadas no `faturamento-service`.

---

## Concorrência e Idempotência

### Concorrência

Foi implementado controle para evitar inconsistências quando duas notas tentam consumir simultaneamente o mesmo saldo.

Em um teste com duas notas disputando a última unidade de um produto, apenas uma operação foi concluída. A segunda recebeu retorno de estoque insuficiente, mantendo o estoque final em zero.

### Idempotência

Também foi implementada proteção contra duas requisições simultâneas para a **mesma nota fiscal**.

O `faturamento-service` utiliza `ConcurrentDictionary` e `SemaphoreSlim` para controlar o processamento de cada nota.

Assim, uma requisição realiza o processamento enquanto a outra aguarda. Ao continuar, a segunda encontra a nota já fechada e não realiza uma nova baixa de estoque.

### Requisitos opcionais

- [x] Tratamento de concorrência
- [x] Idempotência
- [ ] Inteligência Artificial

---

## Detalhamento técnico

### Angular

Os componentes de Produtos e Notas utilizam o ciclo de vida `OnInit`.

O `ngOnInit()` é responsável pelo carregamento inicial dos dados:

```typescript
ngOnInit(): void {
  this.loadInvoices();
}
```

O frontend utiliza **RxJS** através de `Observable` nas chamadas HTTP realizadas pelos services.

Os componentes consomem esses Observables com `subscribe`, tratando os fluxos de sucesso e erro através de `next` e `error`.

A comunicação com as APIs é centralizada em:

- `ProductService`
- `InvoiceService`

Esses services utilizam o `HttpClient` do Angular.

Os formulários utilizam `FormsModule` e `ngModel`. Não foi utilizada biblioteca externa de componentes visuais; a interface foi construída com HTML, CSS e recursos nativos do Angular.

### Backend

Os dois microsserviços utilizam **ASP.NET Core** e **Entity Framework Core**.

Cada serviço possui seu próprio banco SQLite:

```text
estoque-service      → estoque.db
faturamento-service  → faturamento.db
```

O `faturamento-service` utiliza `IHttpClientFactory` para comunicação HTTP com o serviço de estoque.

### LINQ

LINQ é utilizado para consultas, validações, agrupamentos e transformação dos dados.

Entre os métodos utilizados estão:

```text
Any()
FirstOrDefault()
First()
Where()
Select()
GroupBy()
Max()
ToList()
```

`Max()` é utilizado na definição da próxima numeração da nota e `GroupBy()` no agrupamento de solicitações referentes ao mesmo produto.

### Tratamento de erros e exceções

O backend trata situações como:

- Produto ou nota inexistente
- Nota sem produtos
- Quantidade inválida
- Estoque insuficiente
- Nota já fechada
- Falha do serviço de estoque
- Erro na comunicação entre os microsserviços

São retornados códigos HTTP de acordo com cada situação.

Falhas de comunicação são tratadas no `faturamento-service` através de `HttpRequestException`.

No frontend, os erros das chamadas assíncronas são tratados pelo `subscribe` do RxJS e apresentados ao usuário através de mensagens na interface.

---

## Como executar

### Pré-requisitos

- .NET SDK
- Node.js
- npm
- Angular CLI

### 1. Estoque

```bash
cd estoque-service
dotnet run
```

Executado em:

```text
http://localhost:5127
```

### 2. Faturamento

Em outro terminal:

```bash
cd faturamento-service
dotnet run
```

Executado em:

```text
http://localhost:5133
```

### 3. Frontend

Em outro terminal:

```bash
cd frontend
npm install
npm start
```

Acesse:

```text
http://localhost:4200
```

---

## Testes realizados

Foram realizados testes manuais dos principais cenários:

- Cadastro e persistência de produtos
- Criação de notas com múltiplos produtos
- Numeração sequencial automática
- Impressão e baixa de estoque
- Bloqueio de reprocessamento de nota fechada
- Estoque insuficiente sem baixa parcial
- Falha e recuperação do serviço de estoque
- Duas notas concorrendo pelo mesmo saldo
- Duas requisições simultâneas para a mesma nota

---

## Melhorias futuras

- Seleção de produtos através de lista no frontend
- Atualização reativa da interface sem reload completo
- Ampliação dos testes automatizados
- Containerização com Docker
- Configuração das URLs através de variáveis de ambiente
- Integração com IA para análise auxiliar de notas

---

## Vídeo de demonstração

O link do vídeo de demonstração da versão final será disponibilizado após a gravação.
https://drive.google.com/file/d/1nKWx9wT-ik6tLpchrvB_hVBL_8di4IJC/view?usp=sharing
