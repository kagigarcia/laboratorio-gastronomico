# Rede Solidária · Laboratório de Gastronomia Criativa

Sistema do projeto do CEET Vasco Coutinho (CTC 2026/2027, Eixo 2). Quem tem hortifrúti fora do padrão oferece pelo site; a equipe pesa, faz a triagem e comprova o destino. O sistema também acompanha ensaios, oficinas, as 4 metas, os 16 indicadores e os relatórios.

## Como abrir (Windows)

Instale uma vez, os dois gratuitos: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) e [Node.js 24](https://nodejs.org) (usado só para preparar as telas).

| Dois cliques em | O que abre |
|---|---|
| **Abrir demonstracao** | Dados inventados, apagados a cada início. Os acessos de exemplo aparecem na janela preta. |
| **Abrir sistema** | O sistema de verdade. No primeiro uso, abra o endereço `/configurar` mostrado na janela e use o código que aparece lá. |

O navegador abre sozinho. Deixe a janela preta aberta enquanto usa. O guia de duas páginas com imagens está em `docs/Guia de uso — Rede Solidária.pdf`.

## O que cada parte faz

| Parte | Para quê | Quem usa |
|---|---|---|
| Site: Doar, Acompanhar, Aprender | Oferecer alimento, ver onde ele foi parar, oficinas e receitas | Todos, sem senha |
| Receber | Reservar lote e confirmar o peso | Instituição |
| Hoje | Lista do que precisa de atenção, com um botão para cada coisa | Equipe |
| Alimentos | Ofertas, triagem guiada, livro de lotes, planilha e parceiros | Equipe (nomes e contatos de parceiros: só coordenação) |
| Cozinha | Fichas de ensaio, rendimento, fator de correção, pH, ficha técnica e rótulo demonstrativo | Equipe |
| Pessoas | Oficinas, chamada, estudantes e atividades | Equipe |
| Projeto | Indicadores, cronograma com evidências e relatórios prontos para imprimir | Equipe |
| Ajustes | Início das doações reais, contato, acessos e histórico | Coordenação |

**Caderno de teste e caderno oficial.** A chave no alto da tela troca de caderno. O de teste tem faixa amarela, serve para treinar e nunca entra nos números do projeto.

## Regras que o sistema garante

- **Uma vez por lote.** Conta o peso que a instituição confirmou ou o peso líquido usado nos ensaios. Recusa, perda de preparo, compra e lote sem destino ficam fora.
- **Instituição apta.** Sem anuência e responsável técnico cadastrados, não há reserva (Lei nº 15.224/2025, art. 14).
- **Fluxos separados.** Lote de ensaio não vira doação, e protótipo também não.
- **pH até 4,5.** Conserva ou fermentado sem essa medição e sem validação técnica fica como "só educativo".
- **Doação real só depois de validar.** Exige o contato de privacidade e quatro entregas concluídas: autorização institucional, procedimento de triagem, termo de acesso aos dados e teste do fluxo.
- **Dados pessoais.** O contato é apagado quando a oferta é recusada e vai para o cadastro restrito quando ela é recebida. O site mostra só totais.

## Decisões a confirmar com a equipe

- No uso na cozinha conta o peso **líquido**. A proposta manda registrar as perdas de preparo à parte, mas não cita a fórmula.
- Pessoas distintas são contadas pelo **nome completo**, sem diferenciar acentos. Duas pessoas com o mesmo nome contam como uma.
- O site aceita uma publicação de totais por mês.

## Dados e cópia de segurança

Tudo fica em `dados/rede-solidaria.db`, fora do Git. Uma vez por semana, faça uma cópia:

```
dotnet run --project api -- copia
```

Ela vai para `dados/copias` e contém dados pessoais: guarde em local restrito.

O sistema abre só no próprio computador. A hospedagem na internet ficou para depois e vai exigir HTTPS.

## Para quem desenvolve

- `api/`: ASP.NET Core 10 e SQLite. `Dominio/` tem as regras, a equipe, o cronograma e as metas; `Servicos/` o funcionamento; `RedeSolidaria.http` um exemplo de cada chamada.
- `web/`: React e TypeScript. O build vai para `api/wwwroot` e é servido pela própria API. Depois de mudar uma tela: `npm run build` na pasta `web`.
- Testes: `dotnet test api.testes`
- Guia em PDF: `node ferramentas/guia.mjs` (usa o Edge ou o Chrome instalado; antes, `dotnet build api`)
- Mudou uma tabela: `dotnet tool restore` e `dotnet ef migrations add Nome --project api -o Dados/Migracoes`
