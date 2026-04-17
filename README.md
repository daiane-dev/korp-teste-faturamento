# Sistema de Faturamento com Controle de Estoque

Este projeto consiste em um sistema de faturamento integrado a um serviço de controle de estoque, utilizando arquitetura de microsserviços.

## Objetivo

Demonstrar na prática:

- Comunicação entre serviços
- Atualização de estoque a partir de eventos de faturamento
- Tratamento de falhas entre serviços
- Consistência de dados

---

## Arquitetura

O sistema é composto por três partes:

### estoque-service

Responsável por:

- Cadastro de produtos
- Controle de estoque
- Simulação de falhas

### faturamento-service

Responsável por:

- Criação de notas fiscais
- Impressão de notas
- Integração com o serviço de estoque

### frontend (Angular)

Responsável por:

- Interface do usuário
- Cadastro de produtos
- Criação e impressão de notas
- Exibição de mensagens de sucesso e erro

---

## Tecnologias utilizadas

### Backend

- .NET
- ASP.NET Core

### Frontend

- Angular
- TypeScript

### Comunicação

- REST API (HTTP)

---

## Estrutura do projeto

- estoque-service
- faturamento-service
- frontend

---

## Como executar o projeto

### 1. Rodar o serviço de estoque

```bash
cd estoque-service
dotnet run
```

### 2. Rodar o serviço de faturamento

```bash
cd faturamento-service
dotnet run
```

### 3. Rodar o frontend

```bash
cd frontend
npm install
ng serve
```

Acesse no navegador:  
http://localhost:4200

---

## Fluxo de funcionamento

1. Criar um produto
2. Criar uma nota fiscal (status: aberta)
3. Imprimir a nota
4. O sistema realiza a baixa no estoque
5. A nota passa para status: fechada

---

## Testes

### Fluxo normal

- Criar uma nota
- Imprimir a nota
- Verificar:
  - Nota com status "Fechada"
  - Estoque atualizado

### Cenário de falha

Ativar falha no serviço de estoque:

```bash
curl -X POST http://localhost:5127/api/Products/simulate-failure/on
```

Passos:

- Criar uma nova nota
- Tentar imprimir

Resultado esperado:

- Erro ao imprimir
- Nota permanece "Aberta"
- Estoque não é alterado

### Recuperação

Desativar falha:

```bash
curl -X POST http://localhost:5127/api/Products/simulate-failure/off
```

Passos:

- Imprimir novamente a mesma nota

Resultado esperado:

- Nota passa para "Fechada"
- Estoque atualizado corretamente

---

## Considerações finais

Este projeto demonstra:

- Integração entre microsserviços
- Tratamento de falhas em comunicação
- Garantia de consistência de dados
- Simulação de cenários reais de erro

---

## Vídeo de demonstração

https://drive.google.com/file/d/1nKWx9wT-ik6tLpchrvB_hVBL_8di4IJC/view?usp=sharing
