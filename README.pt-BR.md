# Knowledge Retrieval Service

[English](README.md) | **Português**

Uma API web em .NET 9 que guarda documentos e, opcionalmente, permite buscá-los pelo significado. Os embeddings
são gerados **localmente** com um modelo ONNX, sem chamadas a serviços externos de IA e sem custo por requisição.

O serviço cobre a parte de **recuperação** (retrieval) de um sistema RAG (Retrieval-Augmented Generation): ele
encontra os trechos relevantes para uma pergunta e os devolve com a origem (arquivo e página). Ele **não** gera
respostas. Um LLM ou outro cliente pode usar os trechos devolvidos como contexto e citá-los.

> Situação: piloto. As funcionalidades principais estão prontas e foram verificadas com o serviço rodando. Veja
> [Limitações e próximos passos](#limitações-e-próximos-passos) antes de usar em produção.

---

## Funcionalidades

- **Repositório de documentos**: upload, listagem, download, substituição e exclusão de arquivos de qualquer
  formato não executável (executáveis e scripts como `.exe`, `.ps1` e `.js` são bloqueados). O tamanho máximo é
  configurável (50 MB por padrão).
- **Indexação opcional**: cada upload escolhe se só guarda o arquivo ou se também o indexa. Um documento guardado
  pode ser indexado depois, e um indexado pode sair da busca sem que o arquivo seja apagado. Os formatos indexáveis
  são PDF, TXT, Markdown e HTML.
- **Busca semântica**: a pergunta e os trechos dos documentos são comparados pelo significado (similaridade de
  cosseno entre embeddings de 384 dimensões). Os resultados trazem o nome do arquivo e o número da página, para
  que a fonte possa ser citada.
- **A indexação pode ser desligada no serviço inteiro**: nesse caso o modelo de embeddings nem é carregado. Guardar,
  listar e baixar continuam funcionando, e as operações que dependem do modelo respondem `501` com uma mensagem
  clara. O `GET /api/capabilities` informa aos clientes qual modo está ativo.
- **Registro do modelo de embeddings**: cada documento indexado guarda qual modelo gerou os seus vetores. Depois de
  uma troca de modelo, os documentos indexados com o modelo antigo ficam fora da busca (vetores de modelos
  diferentes não são comparáveis), e um aviso é registrado na inicialização.
- **Rótulos de visibilidade**: documentos podem ter rótulos (por exemplo `staff`), e quem chama informa quais
  rótulos pode ver. Isso filtra listagem, detalhe, download e busca. Documentos sem rótulo são visíveis para todos.
  É um filtro de conveniência, não uma barreira de segurança.
- **Atualização parcial de metadados** (`PATCH`): muda a descrição, o tipo ou os rótulos sem reenviar o arquivo.
- **Abrir PDFs no navegador**: `?inline=true` na URL de download exibe o PDF em vez de baixá-lo (útil para links de
  citação como `.../file?inline=true#page=12`).
- Detecção de duplicatas pelo hash do conteúdo (SHA-256), respostas de erro padronizadas (RFC 7807), proteção por
  API key, CORS para clientes no navegador e Swagger UI com a documentação da API.

---

## Arquitetura

A solução segue a Clean Architecture. O domínio (`Core`) não tem dependências externas. Cada parte de
infraestrutura fica no seu próprio projeto, para que uma implementação possa ser trocada ou removida sem mexer no
resto (por exemplo, um futuro `Storage.S3` ao lado do `Storage.FileSystem`).

```mermaid
flowchart LR
    Api["Api<br/>minimal API, Swagger, DI"] --> Application
    Api --> Infra
    Application["Application<br/>casos de uso, validação"] --> Core["Core<br/>entidades, contratos, Result"]
    subgraph Infra["Infraestrutura"]
        Persistence["Persistence<br/>EF Core + SQLite"]
        Storage["Storage.FileSystem"]
        Extraction["DocumentExtraction<br/>PdfPig, HtmlAgilityPack, chunking"]
        Onnx["Embeddings.Onnx.Bert<br/>ONNX Runtime, tokenizador BERT"]
        Disabled["Embeddings.Disabled<br/>usado com a indexação desligada"]
    end
    Infra --> Core
```

| Projeto | Responsabilidade |
|---|---|
| `Api` | Endpoints, filtro de API key, tratamento de erros, CORS, Swagger, composição da aplicação |
| `Application` | Casos de uso (ingestão, indexação, busca, gestão), validação (FluentValidation), similaridade vetorial |
| `Core` | Entidades, DTOs, interfaces, padrão `Result`, normalização de rótulos, hash de arquivos |
| `Infrastructure.Persistence` | `DbContext` do EF Core, mapeamentos, repositório, migrations, filtro de visibilidade |
| `Infrastructure.Storage.FileSystem` | Arquivos físicos no disco local |
| `Infrastructure.DocumentExtraction` | Extração de texto (PDF, TXT, MD, HTML), limpeza e divisão em trechos |
| `Infrastructure.Embeddings.Onnx.Bert` | Embeddings locais com `bge-small-en-v1.5` (int8) no ONNX Runtime |
| `Infrastructure.Embeddings.Disabled` | Gerador substituto, registrado quando a indexação está desligada |

### Fluxo de indexação

```mermaid
flowchart LR
    A[Upload] --> B{Indexar?}
    B -- não --> S[Guarda arquivo + metadados]
    B -- sim --> C[Extrai texto por página] --> D[Limpa] --> E[Divide em trechos] --> F[Gera embeddings localmente] --> S2[Guarda arquivo + metadados + trechos]
```

A busca gera o embedding da pergunta com o mesmo modelo, compara com os vetores dos trechos dos documentos que quem
chama pode ver, e devolve os melhores resultados, ordenados pela pontuação.

---

## Tecnologias

.NET 9 · ASP.NET Core minimal APIs · EF Core com SQLite · ONNX Runtime · Microsoft.ML.Tokenizers ·
`System.Numerics.Tensors` (produto escalar com SIMD) · PdfPig · HtmlAgilityPack · chunker de texto do Semantic
Kernel · FluentValidation · Swashbuckle

---

## Como rodar

### Pré-requisitos

- [SDK do .NET 9](https://dotnet.microsoft.com/download/dotnet/9.0)
- Cerca de 35 MB de disco para os pesos do modelo (só se a indexação for ligada)

### 1. Baixar os pesos do modelo (só para indexação e busca)

Os pesos não estão no repositório porque são arquivos binários grandes. Os arquivos pequenos de tokenizador e de
configuração estão incluídos. A partir da raiz do repositório (PowerShell):

```powershell
$base = "https://huggingface.co/onnx-community/bge-small-en-v1.5-ONNX/resolve/main"
$dest = "models/bge-small-en-v1.5"
Invoke-WebRequest "$base/onnx/model_quantized.onnx"      -OutFile "$dest/onnx/model_quantized.onnx"      -UseBasicParsing
Invoke-WebRequest "$base/onnx/model_quantized.onnx_data" -OutFile "$dest/onnx/model_quantized.onnx_data" -UseBasicParsing
```

Mais detalhes em [models/README.md](models/README.md).

### 2. Escolher o modo

Em `WO.RAG.KnowledgeRetrieval/src/WO.RAG.KnowledgeRetrieval.Api/appsettings.json`:

```json
"Indexing": { "Enabled": true }
```

- `true`: o modelo é carregado na inicialização, e a indexação e a busca ficam disponíveis (exige o passo 1).
- `false`: só armazenamento. O modelo não é carregado nem é necessário.

O valor precisa ser informado: se estiver ausente, o serviço não sobe.

### 3. Executar

```bash
cd WO.RAG.KnowledgeRetrieval
dotnet run --project src/WO.RAG.KnowledgeRetrieval.Api --launch-profile https
```

O banco é criado automaticamente na primeira execução (as migrations do EF Core são aplicadas na inicialização).

Abra o Swagger em **https://localhost:7253/swagger**, clique em **Authorize** e cole a API key de desenvolvimento
`dev-local-key-change-me`.

---

## Exemplos de uso

Enviar um PDF, indexá-lo e rotulá-lo:

```bash
curl -X POST https://localhost:7253/api/documents/upload \
  -H "X-Api-Key: dev-local-key-change-me" \
  -F "file=@manual.pdf" \
  -F "type=1" \
  -F "description=Manual de operação" \
  -F "indexDocumentForSearch=true" \
  -F "visibilityLabels=staff,general"
```

Buscar como alguém que pode ver o rótulo `staff`:

```bash
curl -X POST https://localhost:7253/api/documents/search \
  -H "X-Api-Key: dev-local-key-change-me" \
  -H "X-Visibility-Labels: staff" \
  -H "Content-Type: application/json" \
  -d '{"query": "How do I print a shipping label?", "topK": 5}'
```

Cada resultado traz o texto do trecho, a pontuação, o nome do arquivo, o número da página e o id do documento.

---

## Visão geral da API

Todos os endpoints, menos o `/health`, exigem o cabeçalho `X-Api-Key`.

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/health` | Verificação de que o serviço está no ar (público) |
| `GET` | `/api/capabilities` | Quais recursos opcionais estão ligados (`indexingEnabled`) |
| `GET` | `/api/documents` | Lista os documentos (metadados, situação da indexação, rótulos) |
| `GET` | `/api/documents/{id}` | Metadados de um documento |
| `GET` | `/api/documents/{id}/file` | Baixa o arquivo (`?inline=true` exibe um PDF no navegador) |
| `POST` | `/api/documents/upload` | Envia um arquivo (formulário multipart) e opcionalmente o indexa |
| `PUT` | `/api/documents/{id}` | Substitui o arquivo de um documento existente |
| `PATCH` | `/api/documents/{id}` | Muda descrição, tipo e/ou rótulos (JSON, atualização parcial) |
| `DELETE` | `/api/documents/{id}` | Apaga o documento, os seus trechos, rótulos e o arquivo |
| `POST` | `/api/documents/{id}/index` | Indexa um documento guardado |
| `DELETE` | `/api/documents/{id}/index` | Tira o documento da busca (o arquivo é mantido) |
| `POST` | `/api/documents/search` | Busca semântica |

**Cabeçalho de visibilidade** (`X-Visibility-Labels`, opcional, em listagem, detalhe, download e busca):

| Cabeçalho | Quem chama vê |
|---|---|
| ausente | todos os documentos |
| vazio | só os documentos sem rótulo |
| `staff,general` | os documentos sem rótulo e os que têm pelo menos um desses rótulos |

Os erros seguem o [RFC 7807](https://datatracker.ietf.org/doc/html/rfc7807) (Problem Details): `400` validação,
`401` API key ausente ou errada, `404` não encontrado (ou não visível), `409` conteúdo em conflito, `501` indexação
desligada.

---

## Configuração

| Chave | Padrão | Significado |
|---|---|---|
| `Indexing:Enabled` | obrigatório | Liga ou desliga a indexação e a busca no serviço inteiro |
| `Embedding:ModelPath` / `VocabPath` | `models/bge-small-en-v1.5/...` | Arquivos do modelo, relativos à pasta da aplicação (caminhos absolutos também funcionam) |
| `Embedding:ModelId` | `bge-small-en-v1.5-int8` | Gravado em cada documento indexado. Mude sempre que os arquivos do modelo mudarem |
| `Upload:MaxFileSizeBytes` | `52428800` (50 MB) | Tamanho máximo de upload. O limite do servidor web acompanha automaticamente |
| `FileStorage:BasePath` | `storage` | Pasta dos arquivos guardados |
| `ConnectionStrings:Default` | `Data Source=knowledge-retrieval.db` | Banco SQLite |
| `ApiKey:Key` | chave de desenvolvimento | API key esperada no `X-Api-Key` |
| `Cors:AllowedOrigins` | `["*"]` (qualquer origem) | Origens de navegador autorizadas a chamar a API. `"*"` libera qualquer origem; liste origens específicas para restringir |

A configuração é lida uma vez, na inicialização: reinicie o serviço depois de alterá-la.

---

## Decisões de design

Todas as decisões importantes, com as alternativas consideradas e o motivo de terem sido descartadas, estão
registradas em [docs/decisions.md](docs/decisions.md) (em inglês). Explicações curtas dos conceitos usados
(embeddings, pooling, tokenização, similaridade de cosseno, ciclo de vida na injeção de dependência e outros)
estão em [docs/concepts](docs/concepts).

Alguns exemplos:

- **Embeddings locais com ONNX Runtime** em vez de uma API hospedada: nenhum dado sai do servidor e não há custo por
  requisição. O modelo int8 foi escolhido por ter cerca de um quarto do tamanho do modelo de precisão completa.
- **`bge-small-en-v1.5` em vez de `all-MiniLM-L6-v2`**: o MiniLM corta o texto em 256 tokens sem avisar, menos do
  que os trechos que este serviço produz.
- **Guardar e indexar são capacidades separadas**, para o serviço ser útil como um simples repositório de
  documentos e para a indexação poder ser desligada sem quebrar nada.
- **A regra de visibilidade é implementada uma única vez**, na camada de persistência, e aplicada antes do ranking,
  para que um documento oculto nunca ocupe uma vaga entre os melhores resultados.

---

## Limitações e próximos passos

- **Não há autenticação de usuário.** Os endpoints são protegidos por uma API key compartilhada, que não pode ir para
  o navegador. Autenticação de usuário com papéis é o principal item que falta para produção.
- **Os rótulos de visibilidade vêm de quem chama**, então são um filtro de conveniência, não controle de acesso.
- **Ainda não há testes automatizados.**
- **Só busca semântica.** Identificadores exatos, como códigos de peças, são mal encontrados. A melhoria planejada é a
  busca híbrida (semântica mais palavra-chave/BM25, combinadas por Reciprocal Rank Fusion).
- **Busca por força bruta**: a cada pergunta, todos os vetores visíveis são carregados e comparados. Funciona bem com
  milhares de trechos. Volumes maiores precisam de cache ou de um índice vetorial.
- **Não há OCR**: PDFs digitalizados, só com imagem, não têm texto extraível e não podem ser indexados (mas podem ser
  guardados).
- **Modelo só em inglês.**
- **Duas requisições de indexação simultâneas para o mesmo documento** podem duplicar os trechos (lacuna conhecida).
- **Hospedagem no IIS**: o limite de upload também precisa ser aumentado no `web.config` (`maxAllowedContentLength`).

---

## Licença

Ainda não definida.
