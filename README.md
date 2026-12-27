# Rede Solidária · Laboratório de Gastronomia Criativa

Sistema do projeto do CEET Vasco Coutinho (CTC 2026/2027, Eixo 2). Quem tem hortifrúti fora do padrão oferece pelo site; a equipe pesa, faz a triagem e comprova o destino. O sistema também acompanha ensaios, oficinas, as 4 metas, os 16 indicadores e os relatórios, e monta o livro de receitas, o roteiro capixaba e o relatório final do projeto.

## Como abrir (Windows)

Instale uma vez, os dois gratuitos: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) e [Node.js 24](https://nodejs.org) (usado só para preparar as telas).

| Dois cliques em | O que abre |
|---|---|
| **Abrir demonstracao** | Dados inventados, apagados a cada início. Os acessos de exemplo aparecem na janela preta. |
| **Compartilhar demonstracao** | A mesma demonstração, com um link para mandar a quem está em outro lugar. Veja [Mandar um link para testar](#mandar-um-link-para-testar). |
| **Abrir sistema** | O sistema de verdade. No primeiro uso, abra o endereço `/configurar` mostrado na janela e use o código que aparece lá. |

O navegador abre sozinho. Deixe a janela preta aberta enquanto usa. Baixou uma versão nova? Feche essa janela, apague a pasta `api/wwwroot` e abra de novo, para as telas serem refeitas. O guia de duas páginas com imagens está em `docs/Guia de uso — Rede Solidária.pdf`.

## Mandar um link para testar

**Compartilhar demonstracao** liga a demonstração e cria um endereço temporário na internet, que abre em qualquer celular ou computador.

1. Dê dois cliques. Na primeira vez, se faltar o `cloudflared`, a janela oferece instalar. É um programa gratuito da Cloudflare e não pede conta.
2. Espere a palavra **PRONTO**. Pode levar de alguns segundos a vários minutos, porque a Cloudflare demora a publicar o endereço. Quem abrir antes disso vê um erro e pode continuar vendo por um minuto ou mais.
3. Cole o link na conversa: ele já foi copiado. Para a pessoa testar a parte da equipe, mande também um dos acessos que aparecem na janela.
4. Para encerrar, feche a janela. O link para de funcionar na hora.

O que saber antes de mandar:

- **O link muda a cada vez**, e as senhas também. As da demonstração comum estão escritas neste projeto, que é público, e não entram pelo link.
- **Só a demonstração abre por ele.** O sistema de verdade, com dados de pessoas, não passa por ali.
- **Use dados inventados.** Quem tiver o link vê o site, e tudo passa pelos servidores da Cloudflare, que ficam também fora do Brasil. O que for escrito some na próxima vez que o atalho abrir.
- **Um acesso para cada pessoa.** Quem divide o mesmo acesso derruba os outros ao sair ou ao trocar a senha. Para mandar a várias pessoas, entre como Coordenação e crie os acessos em **Ajustes**.
- **Deixe o computador ligado, na tomada e com internet.** Na tomada ele não dorme sozinho enquanto o link está aberto; na bateria, alguns notebooks dormem. Fechar a tampa também derruba o link.
- **Se não criar o link,** a rede pode estar bloqueando, o que é comum em escola e empresa. Tente pela internet do celular.

É para teste, sem garantia de ficar no ar. Para uso de verdade, veja [Hospedar](#hospedar).

## O que cada parte faz

| Parte | Para quê | Quem usa |
|---|---|---|
| Site: Doar, Acompanhar, Aprender | Oferecer um alimento ou uma caixa com vários, ver onde foi parar, oficinas, receitas, higienização e livro. Também dá para enviar receita ou dica | Todos, sem senha |
| Site: Roteiro capixaba | De onde vêm os ingredientes, como entram na panela e o que o laboratório faz com eles, com fontes | Todos, sem senha |
| Receber | Reservar lote e confirmar o peso | Instituição |
| Hoje | Lista do que precisa de atenção, com um botão para cada coisa | Equipe |
| Alimentos | Ofertas, triagem guiada, livro de lotes, planilha e parceiros | Equipe (nomes e contatos de parceiros: só coordenação) |
| Cozinha | Fichas de ensaio, rendimento, fator de correção, pH, ficha técnica, rótulo demonstrativo, prova de sabor, receitas, livro e roteiro | Equipe (textos do livro: só coordenação) |
| Pessoas | Oficinas, chamada, avaliação antes e depois por QR Code ou papel, estudantes, atividades e autoavaliação | Equipe (apagar dados: só coordenação) |
| Projeto | Indicadores, metas da equipe, cronograma com evidências, relatórios, custos, riscos, pendências, relatório final e fichas em papel | Equipe (pendências: só a coordenação muda) |
| Site: Quem faz | O projeto, as pessoas (responsáveis, estagiários, estudantes) e as instituições: CEET Vasco Coutinho, SECTI, Fapes e Governo do Estado | Todos, sem senha |
| Ajustes | Início das doações reais, aviso de privacidade, busca dos dados de uma pessoa, mês de início do projeto, acessos, equipe mostrada no site e histórico | Coordenação |

**Caderno de teste e caderno oficial.** A chave no alto da tela troca de caderno. O de teste tem faixa amarela, serve para treinar e nunca entra nos números do projeto.

## Aumentar a meta

A meta aprovada na proposta é de **100 kg** e continua sendo o mínimo, no site e nos relatórios. Passou dela, ou quer ir além? Em **Projeto > Indicadores > Mudar metas** (só coordenação), a equipe escolhe uma meta própria maior para quilos, triagens, ensaios, protótipos, oficinas, pessoas e estudantes. O campo vazio volta para a da proposta, e o sistema recusa um número menor que o dela.

O caminho dos quilos ganha marcos, e cada um mostra **o dia em que foi batido**. A data vem dos próprios registros: se um lote for corrigido ou anulado, ela se ajusta sozinha. O relatório final cita as duas metas e as duas datas.

## Fichas em papel

Para quem não tem celular ou internet. Em **Projeto > Fichas** há doação (com canhoto), triagem, termo de entrega, ensaio, receita, inscrição, lista de presença e avaliação. As de oficina e de lote já saem preenchidas com o que o sistema sabe. Cada ficha tem um rodapé para anotar quem lançou, quando e o número no sistema.

**Prazo das oficinas.** Imprima quando quiser, mesmo semanas antes. Chamada, participantes que faltavam e respostas da avaliação só podem ser lançados do dia da oficina até **72 horas** depois do horário dela. A tela Hoje lembra o que falta. Depois do prazo, só a coordenação consegue corrigir uma data errada ou registrar uma ficha assinada que chegou depois, e isso fica no histórico.

**Doação em papel.** Com a senha da equipe aberta, digite em **Doar** e, no último passo, marque que é uma ficha em papel. O registro passa a dizer que a autorização está na ficha assinada, e não que a pessoa leu o aviso no site. Guarde a ficha.

**Menor de 18 anos.** A inscrição pede nome e contato do responsável, e a lista mostra em vermelho quem ainda está sem a ficha assinada. Quando o papel chegar, toque em **Abrir ficha** e marque.

**Resultados.** A média da avaliação e da prova de sabor só aparece depois de encerrar, com três respostas ou mais. O prazo encerra sozinho, ou a equipe toca em **Encerrar e ver o resultado**.

## Quem aparece no site

Em **Ajustes > Quem faz o projeto** (só coordenação): cadastre cada pessoa, com foto, função e currículo. Ela só aparece no site com a data da autorização assinada e o lugar onde a folha está guardada; para menores de 18 anos, quem assina é o responsável. Excluir a pessoa apaga a foto. As proponentes já vêm cadastradas e aparecem pelo nome, como na proposta. Dá para editar, trocar e excluir como qualquer pessoa; foto e frase também dependem da autorização.

As marcas do Governo do Estado, da SECTI, da Fapes e da escola entram na mesma tela. Use só arquivos oficiais, com autorização da comunicação de cada órgão. Os [manuais do Governo](https://identidadevisual.es.gov.br/manual/manual-de-identidade-visual) são públicos.

## Histórico e segurança

Em **Ajustes > Histórico de ações** (só coordenação):

- **O que fica registrado:** entradas, saídas, tentativas recusadas, tudo o que foi criado, alterado ou apagado, planilhas baixadas e termos de parceiros abertos. Pesos, datas e situações aparecem com o valor antigo e o novo.
- **O que não fica:** nomes, contatos e textos aparecem só pelo nome do campo, para que apagar os dados de alguém continue valendo. Quem tem acesso aparece com o nome; depois de sair e pedir para apagar os dados, aparece só como “acesso” e o número. As respostas da avaliação, da prova de sabor e da autoavaliação não geram registro, porque a hora ajudaria a descobrir quem respondeu.
- **Ninguém altera nem apaga.** Não há tela para isso, e o banco recusa. Cada registro leva um selo ligado ao anterior; **Conferir agora** mostra se alguém mexeu direto no arquivo do banco. O relatório impresso traz o número e o selo do momento: guarde-o, porque quem tiver o arquivo do banco e souber programar poderia refazer todos os selos, mas não os que já estão no papel.

**Senhas.** A coordenação cria o acesso e o sistema sorteia uma senha provisória, mostrada uma vez só. No primeiro acesso, a pessoa escolhe a dela: 10 caracteres ou mais, 15 para a coordenação, e as fáceis de adivinhar são recusadas. As senhas são guardadas embaralhadas e a entrada trava depois de 8 tentativas. Trocar a senha ou sair encerra as sessões em todos os aparelhos. Se a coordenação perder a senha, gere outra no computador do sistema:

```
dotnet run --project api -- nova-senha email@da.pessoa
```

## Como aplicativo no celular

O site pode ser instalado na tela inicial do Android, do iPhone ou do computador, pelo botão **Instalar como aplicativo** (no rodapé do site e em Ajustes). No celular, isso só funciona com HTTPS, que vem com a hospedagem. O aplicativo precisa de internet e não guarda dados pessoais no aparelho. Publicar na Play Store é um passo à parte, também depois da hospedagem.

## Livro de receitas

Em **Cozinha > Livro**. Ele se monta sozinho com as receitas, as dicas e os protótipos publicados: capa, sumário, cuidados, higienização, receitas por tipo de prato, segurança, fontes e contracapa com QR Code. A primeira foto de cada receita aparece no livro. Para gerar o PDF, toque em **Salvar em PDF** e, na janela de impressão, escolha “Salvar como PDF” (use o Edge ou o Chrome). As páginas saem em A5.

Conserva, fermentado, farinha e desidratado entram pelo ensaio e pelo protótipo, com as medições, e não como receita comum. O que não funcionou também entra: marque “Contar no livro” no ensaio e explique o motivo.

Em **Capa e textos**, a coordenação escolhe a licença aberta (Creative Commons). Combine antes com a escola e a SECTI.

## Roteiro capixaba

Em **Cozinha > Roteiro**. Cinco paradas já vêm escritas, com fontes oficiais, mas nada aparece no site antes de alguém da equipe revisar e publicar. É material de estudo: não vende passeio nem promete visita. Foto só entra com crédito e autorização.

## Prova de sabor e autoavaliação

- **Prova de sabor** (**Cozinha > Sabor**): notas de 1 a 9 para aparência, cheiro, sabor, textura e geral, por QR Code ou papel, sem nome. A pessoa vê ingredientes e alergênicos antes. Segue o mesmo prazo de 72 horas.
- **Em aula**, as notas servem só para ajustar a receita: o relatório final cita quantas pessoas provaram, sem as médias. **Com convidados**, o sistema exige protótipo validado e o parecer do comitê de ética.
- **Autoavaliação** (**Pessoas > Autoavaliação**): cada estudante diz o que já faz sozinho em rendimento, boas práticas e registro.
- Os resultados só aparecem depois de encerrar e a partir de três respostas, para ninguém ser identificado.

## Custos, riscos e relatório final

Em **Projeto > Custos**, anote cada gasto com a nota. Em **Projeto > Riscos**, comece pelos oito riscos da proposta e ajuste com a equipe. O **Relatório técnico final**, em **Projeto > Relatórios**, junta tudo sozinho: metas previstas e realizadas com evidência, entregas, ensaios, viabilidade, aprendizagem, o que não funcionou, custos, riscos e como repetir em outra escola. A equipe escreve cinco textos curtos.

## O que ainda falta decidir

Em **Projeto > Pendências** fica o que a escola, a SECTI e a equipe ainda precisam decidir ou providenciar. A coordenação inclui, edita e exclui o que quiser; a equipe só lê. **Usar a lista sugerida** traz 11 itens de privacidade, segurança e hospedagem, sem nenhuma resposta pronta.

- Cada pendência tem explicação, quem decide, prazo, decisão, data e documento anexado. A tela Hoje avisa uma semana antes do prazo.
- **As doações reais só começam depois que isto estiver resolvido:** marque nas que forem obrigatórias, e elas passam a valer em **Ajustes > Doações reais**.
- **Mostrar no aviso de privacidade:** publica o título e a decisão no site, depois de resolvida.
- Se duas pessoas mudarem a mesma pendência ao mesmo tempo, a segunda é avisada e nada se perde. No aviso de privacidade também.

## Login do governo (preparado, desligado)

O sistema já sabe entrar com **Acesso Cidadão** ou **Gov.br** (OpenID Connect com PKCE). Sem a credencial, nada aparece na tela e a entrada continua por e-mail e senha.

1. **Peça a credencial.** No Acesso Cidadão, o pedido é feito por um [servidor estadual responsável pelo sistema](http://docs.developer.acessocidadao.es.gov.br/Integracao/CriarSistema/). O Gov.br direto exige [domínio oficial de governo e HTTPS](https://acesso.gov.br/roteiro-tecnico/solicitacaocredencialprocesso.html).
2. **Cadastre lá os endereços** `https://SEU-SITE/api/oficial/retorno` (volta da entrada) e `https://SEU-SITE/api/oficial/saida` (volta da saída).
3. **Preencha no servidor**, em variáveis de ambiente: `LoginOficial__ClienteId` e `LoginOficial__Segredo`. O segredo nunca vai para o Git. Para o Gov.br, mude também `LoginOficial__Nome`, `LoginOficial__Autoridade` e `LoginOficial__Escopos`.
4. **Cada pessoa liga a conta uma vez**, em Ajustes, já dentro do sistema e confirmando a senha. Ter conta no governo não dá acesso: quem cria acesso é a coordenação.

O CPF e o nome vindos do governo não são guardados. Fica só um código calculado com a chave `dados/login-oficial.chave`. Guarde uma cópia dela longe da cópia do banco. Se ela se perder, ninguém fica de fora: entra-se com e-mail e senha e liga-se a conta de novo.

## Regras que o sistema garante

- **Uma vez por lote.** Conta o peso que a instituição confirmou ou o peso líquido usado nos ensaios. Recusa, perda de preparo, compra e lote sem destino ficam fora.
- **Instituição apta.** Sem anuência e responsável técnico cadastrados, não há reserva (Lei nº 15.224/2025, art. 14).
- **Fluxos separados.** Lote de ensaio não vira doação, e protótipo também não.
- **pH até 4,5.** Conserva ou fermentado sem essa medição e sem validação técnica fica como "só educativo".
- **Doação real só depois de validar.** Exige o contato de privacidade, quatro entregas concluídas (autorização institucional, procedimento de triagem, termo de acesso aos dados e teste do fluxo), a lista de pendências montada e, nela, as que a coordenação marcar como obrigatórias.
- **Caixa com vários produtos.** Cada produto é pesado e vira um lote. A caixa inteira conta como **uma** operação.
- **Avaliação das oficinas.** O questionário abre no dia da oficina, fecha 72 horas depois e não pede nome. Compara a turma, não cada pessoa.
- **Arquivos.** Fotos e PDFs de até 10 MB. A foto é reduzida e perde a localização antes de ser enviada. Termos de parceiros: só a coordenação vê.
- **Dados pessoais.** O contato é apagado quando a oferta é recusada e vai para o cadastro restrito quando ela é recebida. O contato de quem fez oficina fecha para a equipe depois de 72 horas. O site mostra só totais.

## Decisões a confirmar com a equipe

- No uso na cozinha conta o peso **líquido**. A proposta manda registrar as perdas de preparo à parte, mas não cita a fórmula.
- Pessoas distintas são contadas pelo **nome completo**, sem diferenciar acentos. Duas pessoas com o mesmo nome contam como uma.
- As seis perguntas da avaliação das oficinas (`api/Dominio/Questionario.cs`) foram escritas a partir dos temas do projeto. A professora responsável deve validar antes de usar com o público.
- As receitas da demonstração são exemplos. Teste e valide cada uma antes de publicar no caderno oficial.
- As 72 horas para lançar contam a partir do horário marcado da oficina (`HorasParaLancar`, em `api/Dominio/Projeto.cs`).
- O texto do termo de entrega em papel é um modelo. A coordenação deve conferir antes de usar em uma entrega real.
- O site aceita uma publicação de totais por mês.
- Quanto tempo guardar os dados pessoais, quem responde por eles e por que a lei permite cada uso: decisão da escola com a SECTI. Está em **Projeto > Pendências**, e a resposta vai em **Ajustes > Aviso de privacidade**.
- O projeto começa em **janeiro de 2027**. Se o termo de outorga trouxer outro mês, mude em Ajustes e os prazos mudam junto.
- A chance e o tamanho de cada risco (`api/Dominio/MatrizDeRiscos.cs`) são um ponto de partida, e não vêm da proposta. A equipe precisa revisar.
- Os textos do roteiro (`api/Dominio/RoteiroInicial.cs`) têm fonte, mas a parada do mamão está sem fonte para o uso na cozinha capixaba. Complete antes de publicar.

## Dados e cópia de segurança

Tudo fica em `dados/rede-solidaria.db`, fora do Git. O arquivo **não tem senha própria**: quem o copia consegue ler. Ligue a criptografia do disco (BitLocker, no Windows) no computador do projeto.

Faça uma cópia por dia de uso, de preferência em outro disco, também cifrado:

```
dotnet run --project api -- copia "E:\copias-rede"
```

Sem o endereço, ela vai para `dados/copias`. Cada cópia é conferida na hora, e ficam só as 8 mais novas. Para fazer sozinha todo dia às 18h, rode uma vez no PowerShell, trocando os dois caminhos:

```powershell
schtasks /Create /TN "Copia Rede Solidaria" /SC DAILY /ST 18:00 /TR "dotnet run --project C:\laboratorio-gastronomico\api -- copia E:\copias-rede"
```

**Para voltar uma cópia**, feche o sistema e rode o comando abaixo. O banco que estava em uso é guardado antes em `dados/copias`, mesmo se estiver danificado. Ele tem dados pessoais: apague os arquivos que o comando mostrar quando conferir que está tudo certo. Teste isso uma vez, antes de precisar.

```
dotnet run --project api -- restaurar "E:\copias-rede\NOME-DA-COPIA.db"
```

## Hospedar

Ficou para depois. Hoje o sistema de verdade só abre no próprio computador, e os QR Codes com o endereço dele não abrem no celular. Quando for a hora:

1. Combine com a SECTI o lugar. Dados pessoais fora do Brasil têm regras próprias (LGPD, art. 33).
2. Informe o endereço em `EnderecoPublico`, no `api/appsettings.json` ou em variável de ambiente, como `https://rede.exemplo.gov.br`. O sistema recusa qualquer outro endereço e qualquer acesso sem HTTPS.
3. Ponha um servidor de entrada (nginx, Caddy ou IIS) **na mesma máquina**. Ele precisa manter o `Host` e escrever por cima, nunca somar, os avisos `X-Forwarded-For` e `X-Forwarded-Proto`. Sem isso, o sistema se recusa a abrir. No IIS com o sistema rodando dentro dele, que é o padrão do ASP.NET Core, a pessoa chega direto e não há avisos: ponha `SemServidorDeEntrada` como `true`. Só faça isso se nada na frente do IIS, como um balanceador, trocar o endereço de quem acessa. No nginx:

```nginx
server {
    listen 443 ssl;
    server_name rede.exemplo.gov.br;
    # ssl_certificate e ssl_certificate_key do seu certificado
    client_max_body_size 12m;
    location / {
        proxy_pass http://127.0.0.1:5080;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $remote_addr;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

4. Guarde o registro de acesso do servidor de entrada por seis meses, em lugar restrito, e depois apague. É o que o aviso de privacidade promete.
5. Conte no aviso onde os dados ficam e qual empresa hospeda: em **Projeto > Pendências**, resolva a da hospedagem e marque para mostrar no aviso de privacidade.
6. Peça à equipe de tecnologia da SECTI um teste de segurança antes de abrir ao público.

A demonstração não faz parte da hospedagem: os acessos dela são conhecidos. Pela internet, ela só abre com **Compartilhar demonstracao**, que sorteia outras senhas.

## Proteção de dados

O sistema foi feito para ajudar a cumprir a [LGPD](https://www2.camara.leg.br/legin/fed/lei/2018/lei-13709-14-agosto-2018-787077-normaatualizada-pl.html), mas nenhum programa cumpre a lei sozinho. Antes de receber dados de verdade:

1. **Complete o aviso** em **Ajustes > Aviso de privacidade**: contato, quem responde, encarregado de dados, por que a lei permite, prazo dos contatos (de 5 dias ou mais), idade mínima das oficinas e, para cada público, até quando guardar depois do fim do projeto. A própria tela diz o que falta. A tela Hoje lembra a coordenação uma semana antes do fim do prazo dos contatos; quem apaga é ela. O que ficar em branco aparece como pendente no site. A data do aviso muda sozinha e fica guardada com cada autorização feita no site. Quando o aviso muda, o texto anterior da escola continua em **Versões anteriores**, para mostrar o que cada pessoa leu. O texto fixo do aviso vem com o sistema: se uma atualização mudar esse texto, a versão também muda sozinha.
2. **Confira os quatro rascunhos** de [docs/privacidade](docs/privacidade) com o [encarregado de dados da SECTI](https://secti.es.gov.br/encarregado-de-dados): [usos dos dados](docs/privacidade/1-usos-dos-dados.md), [o que fazer em um vazamento](docs/privacidade/2-se-houver-vazamento.md), [riscos para as pessoas](docs/privacidade/3-riscos-para-as-pessoas.md) e [pedidos para ver, corrigir ou apagar](docs/privacidade/4-pedidos.md). Anexe as versões assinadas em **Projeto > Pendências**.
3. **Pergunte ao comitê de ética**, antes da primeira oficina, se o questionário de antes e depois precisa de parecer.

A lei europeia (GDPR) não se aplica a um site em português, para moradores daqui. Reveja se o projeto fechar parceria na Europa, traduzir o site ou hospedar fora.

## Para quem desenvolve

- `api/`: ASP.NET Core 10 e SQLite. `Dominio/` tem as regras, a equipe, o cronograma e as metas; `Servicos/` o funcionamento; `RedeSolidaria.http` um exemplo de cada chamada.
- `web/`: React e TypeScript. O build vai para `api/wwwroot` e é servido pela própria API. Depois de mudar uma tela: `npm run build` na pasta `web`.
- Testes: `dotnet test api.testes`
- Guia em PDF: `node ferramentas/guia.mjs` (usa o Edge ou o Chrome instalado; antes, `dotnet build api`)
- Mudou uma tabela: `dotnet tool restore` e `dotnet ef migrations add Nome --project api -o Dados/Migracoes`
