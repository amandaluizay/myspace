# MySpace — instruções iniciais do frontend

## Decisões confirmadas pela usuária

As instruções desta seção foram confirmadas durante a implementação e devem ser tratadas como requisitos permanentes nas próximas alterações da interface.

- Todo texto exibido na interface deve estar em **inglês**.
- Não escrever slogans, frases motivacionais, explicações decorativas ou qualquer outro texto que não tenha sido solicitado explicitamente.
- Quando houver uma área destinada a imagem ou elemento visual ainda não fornecido, exibir apenas o placeholder literal **`<some element here>`**.
- A usuária escolherá e fornecerá as imagens e os elementos visuais definitivos.
- Os encaixes de imagem devem aceitar arquivos PNG, JPG ou JPEG por meio de uma estrutura reutilizável e separada da tela.
- A troca de uma imagem não deve exigir alteração no layout ou no XAML da tela; deve bastar substituir ou adicionar o arquivo correspondente na pasta `myspace.screen/Assets`.
- Todos os nomes de arquivos e modos de exibição dos assets devem ficar centralizados em `myspace.screen/Configuration/VisualAssets.cs`; não escrever nomes de imagens ou decisões de escala diretamente no XAML.
- A usuária pode escolher qualquer nome de arquivo PNG, JPG ou JPEG e alterar somente a string correspondente em `VisualAssets.cs`, sem precisar renomear a imagem.
- Cada asset deve possuir um `DisplayMode` configurável na mesma classe: `Fill` (preenche com corte), `Fit` (imagem inteira), `Stretch` (estende podendo distorcer), `Tile` (repete no tamanho original) ou `Center` (tamanho original centralizado).
- Na janela principal, o slot lateral `main-photo` substitui o antigo card de resumo e é reservado para uma foto escolhida pela usuária.
- O slot `header-element`, no painel principal, é reservado para um elemento visual escolhido pela usuária.
- O slot `header-element` deve ocupar uma faixa própria de aproximadamente 660 × 118 px entre o **Main Panel** e o calendário; ele não deve permanecer dentro do Main Panel.
- A informação com a quantidade de tarefas do dia e de tarefas pendentes deve aparecer no **Main Panel**, não no slot lateral.
- A janela principal deverá incluir um calendário na área de conteúdo abaixo do **Main Panel**, aproximadamente na região indicada pela usuária na captura de referência de 10/09/2026.
- O calendário deve ficar ancorado à esquerda nessa região, imediatamente abaixo do **Main Panel**, com tamanho aproximado de 660 × 460 px; não centralizar o calendário na área principal e não fazê-lo ocupar toda a largura disponível.
- O calendário deve começar abaixo da faixa `header-element`, preservando 15 px de separação entre os dois elementos.
- O calendário não deve ser desenhado ou implementado até a usuária enviar os moodboards específicos dessa visualização.
- A estrutura, o estilo das células, a navegação, os estados e os elementos do calendário serão definidos a partir desses moodboards; não presumir essas decisões antecipadamente.
- A composição possui dois backgrounds independentes, ambos substituíveis pela usuária e compatíveis com PNG, JPG ou JPEG sem alterações no layout ou no XAML.
- O asset `outer-window-background` preenche o fundo externo da aplicação, atrás da janela rosa desenhada.
- O asset `inner-window-background` preenche somente o interior da janela rosa desenhada, atrás do calendário e dos painéis.
- O asset `inner-window-background` usa `Tile` como configuração inicial, mas seu `DisplayMode` pode ser alterado em `VisualAssets.cs` quando a imagem escolhida exigir outro comportamento.
- Não reutilizar o mesmo slot para essas duas camadas. Somente os cards e componentes funcionais permanecem opacos para preservar a legibilidade.
- Moodboards do calendário recebidos em 10/09/2026: usar como direção visual a grade mensal ampla, moldura rosa inspirada em pasta/papelaria, abas para os dias da semana, células claras, datas com alta legibilidade e áreas próprias para elementos decorativos fornecidos pela usuária.
- Não copiar nem incorporar personagens, fotografias, ilustrações, textos ou artes presentes nos moodboards do calendário.
- O calendário deve permitir navegar entre os meses e selecionar uma data como comportamento local de interface.
- O calendário consome `GetMonthTasksAsync` ao abrir e ao navegar entre meses. Dias associados a tarefas reais exibem um coração compacto; o hover mostra nome e horário das tarefas daquele dia.
- Um duplo clique em qualquer dia do calendário abre o modal `Add task` como uma nova tarefa `Casual`, com `Start` preenchido para o dia escolhido às `09:00` e os demais campos limpos.
- Não simular dados de tarefas no calendário e não criar soluções improvisadas para substituir operações ausentes no backend.
- Para exibir ou buscar tarefas por uma data ou mês arbitrário, verificar primeiro a interface pública do serviço. Se ela não oferecer essa consulta, informar à usuária qual operação será necessária e aguardar autorização antes de qualquer alteração no backend.
- O calendário terá o slot substituível `calendar-element`; os backgrounds usarão os slots separados `outer-window-background` e `inner-window-background`.
- O slot `calendar-element` deve usar ajuste integral (`Uniform`), sem recortar a imagem, centralizado em uma coluna lateral de aproximadamente 150 px para acomodar a personagem.
- Cada bloco principal deve aceitar seu próprio background substituível, sem compartilhar o mesmo arquivo: `calendar-background`, `task-menu-background` e `main-panel-background`. Esses slots são adicionais aos backgrounds externo e interno da janela.
- Os backgrounds dos blocos devem permanecer atrás de uma camada clara translúcida para preservar a legibilidade dos controles e textos.
- A tipografia deve ter mais personalidade e se aproximar das referências de fontes bubble, whimsical, handwritten e pixel, mantendo fontes legíveis para conteúdo funcional.
- Enquanto fontes externas não forem fornecidas, usar uma pilha local com fallbacks: display arredondado, escrita manual, UI amigável e mono retrô. Downloads futuros somente de fontes gratuitas, com licença confiável e origem verificável.
- Fontes fornecidas pela usuária em `C:\Users\amanda\Downloads\fonts` foram incorporadas ao projeto em `myspace.screen/Assets/Fonts`, preservando também o arquivo de licença recebido. Elas devem ser empacotadas como recursos WPF para não depender de instalação no Windows.
- As fontes incorporadas devem ser referenciadas relativamente ao `Styles/Theme.xaml` por `../Assets/Fonts/#Nome interno`, conforme o mecanismo de recursos do WPF. Cada família decorativa deve ter fallback explícito para evitar desaparecimento de texto caso um arquivo não possa ser carregado.
- Hierarquia tipográfica corrigida por UX: fontes decorativas devem aparecer somente na marca, em títulos grandes e nas exceções explicitamente aprovadas. Bigcurls é usada nos títulos principais, Wizards Magic na marca e The Garden of Lights nos títulos de painéis. Textos pequenos, botões, campos, rótulos e metadados usam Trebuchet MS/Segoe UI; pequenos rótulos técnicos podem usar Cascadia Mono/Consolas. Não usar uma fonte apenas para aproveitar todos os arquivos disponíveis.
- Exceção tipográfica confirmada pela usuária: os nomes dos dias da semana no calendário devem continuar usando CurlyShirley em 13 px.
- Ajuste tipográfico confirmado: `MAIN PANEL` usa Bigcurls; a frase com a contagem de tarefas usa The Garden of Lights para melhorar a leitura. No cabeçalho do calendário, o nome do mês usa CurlyShirley em tamanho maior e o ano é um elemento separado em Trebuchet MS/Segoe UI com peso forte.
- O bloco 1 indicado pela usuária deve conter uma lista permanente de tarefas do dia, inspirada no moodboard de to-do list, posicionada à direita do conjunto formado por `header-element` e calendário.
- A lista deve usar somente dados reais de `GetTodayTasksAsync`; não criar tarefas de exemplo nem simular alterações de status.
- Cada tópico (`Financial`, `Health`, `Selfcare`, `Hobbies`, `Knowlege`, `Work` e `Other`) deve ter seu próprio ícone PNG configurável em `VisualAssets.cs`.
- Tarefas concluídas aparecem riscadas e com opacidade reduzida; tarefas pendentes aparecem com opacidade normal.
- O checkbox deve representar o status real. Para torná-lo interativo e persistente, o backend precisará expor uma operação pública de alteração de status, como `SetTaskStatusAsync(Guid taskId, ETaskStatus status)`. Não implementar persistência apenas em memória.
- O bloco da to-do list deve oferecer os slots `TodoListBackground`, `TodoHeaderElement`, `TodoAccentElement` e `TodoFooterElement`. Todos os elementos decorativos e ícones serão PNG e devem ser exibidos sem borda.
- O bloco da to-do list deve parecer uma janela de computador Y2K/Windows 2000. O chrome usa exclusivamente a paleta específica `#e27396`, `#ea9ab2`, `#efcfe3`, `#eaf2d7` e `#b3dee2`, com moldura externa amarelo pastel. O chrome não altera o tamanho externo aprovado nem substitui os assets internos.
- O título interno `Today's tasks` usa CurlyShirley, como o nome do mês no calendário, em 29 px e centralizado. A barra de título externa da janela mantém a fonte pixel própria do chrome Y2K.
- O título interno `Today's tasks` usa o rosa `#e27396` da paleta específica da janela do to-do.
- Todas as molduras dos componentes tratados visualmente como janelas usam o amarelo pastel `#fff0b8`. Essa regra abrange a janela principal desenhada, o `Main Panel`, a janela do to-do, a moldura da foto principal, o `Task Menu` e a moldura externa do calendário. Não altera bordas internas de tarefas ou botões.
- O cabeçalho do modal `Add task` usa somente o amarelo pastel `#fff0b8`, sem degradê. O título usa a fonte UI monoespaçada/pixel legível, e não uma fonte decorativa.
- O modal `Add task` oferece dois slots independentes e configuráveis em `VisualAssets.cs`: `AddTaskBackground`, atrás de uma camada clara translúcida, e `AddTaskElement`, em uma área lateral própria que não se sobrepõe aos campos.
- No modal `Add task`, os controles de recorrência aparecem somente quando o tipo é `Current`. A pessoa escolhe hora, minuto e um ou mais dias da semana; a expressão final é gerada por `CronHelper`.
- `Start`, `End` e `Deadline` usam o mesmo seletor de data e hora: calendário para o dia, listas roláveis para hora e minuto e suporte a digitação direta.
- Quando o tipo é `Current`, somente `Start date` permanece visível entre os campos de data e aparece como um botão de calendário sem o texto padrão `Select a date`; a hora vem do controle de recorrência. `End` e `Deadline` ficam ocultos nesse tipo.
- Nos demais tipos, `Start`, `End` e `Deadline` também usam somente o botão compacto para escolher o dia, sem o texto padrão `Select a date`; os seletores de hora e minuto permanecem ao lado.
- Os botões usam cantos arredondados de forma consistente em toda a interface.
- A confirmação de tarefa salva aparece como um aviso compacto alinhado à direita, com fundo verde pastel muito claro, borda verde suave e texto oliva; ela não ocupa toda a largura do conteúdo.
- As bordas dos campos de texto, seletores e listas suspensas acompanham o mesmo acabamento arredondado dos botões.
- O bloco da to-do list tem 550 px de largura e altura fluida: começa ao lado do `header-element` e se estende até a base útil da janela interna desenhada, independentemente da altura do calendário.
- A tela principal não deve possuir barra de rolagem própria. Somente conteúdos internos que realmente podem exceder seu espaço, como a lista de tarefas, podem rolar dentro do respectivo bloco.
- O `TodoHeaderElement` é exibido em aproximadamente 386 × 125 px, preservando a proporção original do PNG. O `TodoAccentElement` é exibido em 48 × 48 px e o `TodoFooterElement` em 52 × 52 px, também sem distorção. Eles ficam em áreas próprias, fora da lista rolável, e nunca devem cobrir tarefas, horários ou a barra de rolagem.
- Cada linha de tarefa tem altura mínima de 62 px. O horário aparece junto aos metadados abaixo do nome, em vez de ficar isolado na borda direita. A barra de rolagem interna tem 8 px e a lista deve preencher toda a altura disponível entre o título e a faixa inferior decorativa.
- Paleta principal escolhida pela usuária: `#89d2a3`, `#b5e8a4`, `#ffc8c4`, `#ffb0c4`, `#ff97c4`, o destaque `#26ffe6` e o verde-oliva escuro `#354d12`. As paletas anteriores deixam de fazer parte do tema; usar somente branco e tinta escura como neutros adicionais necessários para contraste e legibilidade.
- Usar `#354d12` como contraste escuro em títulos e conteúdo sobre os tons verdes/ciano, preservando o quase-preto neutro onde ele for necessário para legibilidade.
- A barra superior da janela desenhada usa gradiente ciano `#26ffe6` → verde `#89d2a3` → menta `#b5e8a4`, para se separar claramente do background rosa.
- A marca `MYSPACE.EXE` usa a fonte UI monoespaçada/pixel legível (`Cascadia Mono`/`Consolas`) em vez da fonte decorativa gótica.
- A barra `MYSPACE.EXE` possui um toggle de lua/sol para modo noturno restrito às superfícies brancas e off-white. O toggle não altera backgrounds fornecidos pela usuária, PNGs, gradientes coloridos, cards coloridos ou a paleta principal; ele escurece somente painéis claros, campos, células claras do calendário e cartões brancos, ajustando os respectivos textos para manter contraste.
- Exceção confirmada posteriormente: o modo noturno também escurece visualmente o `InnerWindowBackground` com uma camada preta translúcida. A imagem configurada não é modificada nem substituída, e o `OuterWindowBackground` permanece inalterado.
- Evitar aparência monocromática: distribuir as cores por função, usando verde/ciano nos cabeçalhos e ações secundárias e rosa/coral nas ações e superfícies complementares. As linhas da lista alternam deterministicamente entre as seis cores claras da paleta para continuar variadas mesmo quando todas as tarefas pertencem ao mesmo tópico; o tópico continua sendo identificado pelo ícone e pelo texto.
- Na faixa abaixo do Main Panel, preservar as proporções aprovadas: calendário com 660 px e to-do com 550 px. Alterações solicitadas somente para cores não autorizam redimensionar ou esticar esses blocos.
- Composição atualizada conforme a marcação da usuária: o `Main Panel` ocupa somente a coluna de 660 px do calendário; o to-do começa no mesmo alinhamento superior do `Main Panel` e preenche verticalmente toda a coluna direita de 550 px até a base útil da janela interna.
- A área à direita da barra lateral fixa é composta por três blocos horizontais reordenáveis: calendário (`Main Panel` + banner + calendário), to-do e espaço vazio reservado para conteúdo futuro.
- As larguras pertencem aos blocos e viajam com eles durante o arraste: o bloco do calendário preserva 660 px de conteúdo, o to-do preserva 550 px e o bloco vazio absorve o espaço restante. Arrastar altera somente a ordem; não estica nem comprime o conteúdo.
- O bloco do calendário é arrastado pela barra do `Main Panel`; o to-do é arrastado por sua barra de título Y2K. Soltar em outro dos três blocos troca as duas posições.
- O bloco do calendário possui o slot substituível `CalendarFooterElement` na faixa restante abaixo do calendário. O slot acompanha o bloco durante o arraste, ocupa os 660 px de largura disponíveis e sua altura se adapta ao espaço vertical restante.
- O `CalendarFooterElement` recebe aproximadamente 95–100 px de altura na janela maximizada; para ampliar a área sem alterar banner ou calendário, a separação entre o banner e o calendário foi reduzida para 8 px e a margem superior do slot inferior foi removida.
- Novas decisões fornecidas pela usuária devem ser acrescentadas a esta seção conforme forem confirmadas.

## Objetivo

Criar a interface desktop do **MySpace**, um calendário pessoal executado localmente no Windows. A aplicação deve ser agradável para uso diário, rápida e simples, aproveitando o backend e o banco SQLite que já existem nesta solução.

## Limite de escopo

- Trabalhar **somente no frontend**.
- A pessoa responsável pelo projeto define **todos os elementos, conteúdos e funcionalidades** presentes em cada tela.
- Não adicionar por iniciativa própria botões, painéis, filtros, menus, atalhos, indicadores, campos, fluxos ou funcionalidades que não tenham sido solicitados.
- Quando uma tela for descrita com uma única funcionalidade, implementar somente essa funcionalidade, sem complementá-la com recursos presumidos.
- A liberdade de criação se limita à apresentação visual dos elementos solicitados: composição, cores, tipografia, espaçamentos, bordas, estados visuais e demais acabamentos orientados pelo moodboard.
- Não alterar projetos, entidades, serviços, repositórios, migrations, tabelas ou regras já existentes no backend sem uma solicitação explícita futura.
- O frontend pode consumir as interfaces públicas da camada de aplicação, mas adaptações necessárias no backend devem apenas ser documentadas, não implementadas.
- Manter o projeto `WinFormsApp1` intocado até a definição final da tecnologia de interface.
- Não criar nem alterar migrations e não modificar diretamente o arquivo SQLite.

## Validação e testes — decisão da usuária

- A validação do agente deve ficar restrita à UI/UX da tela: composição, legibilidade, espaçamentos, cores, redimensionamento e clareza das interações solicitadas.
- Os testes funcionais serão realizados pela usuária, que avisará quando quiser investigar algum problema.
- Não revisar, auditar ou testar funcionalidades, regras ou comportamento do backend por iniciativa própria.
- Só realizar debug quando a usuária solicitar explicitamente.
- Se uma operação solicitada não estiver disponível na interface pública do serviço, apenas avisar sobre a dependência necessária para conectar a UI, sem ampliar isso para uma revisão do backend.
## Regra para imagens

- Não gerar imagens, ilustrações, fotografias, texturas ou outros recursos visuais com IA.
- Não escolher imagens definitivas em nome da pessoa responsável pelo projeto.
- Quando o layout pedir uma imagem, criar apenas o espaço reservado e a estrutura necessária para receber posteriormente o arquivo escolhido pela pessoa responsável.
- O espaço reservado pode indicar proporção, dimensões recomendadas, recorte e comportamento de preenchimento, sem produzir o conteúdo visual.
- Ícones também só serão incluídos quando forem explicitamente pedidos; o estilo ou a biblioteca poderá ser sugerido, mas a inclusão dependerá de aprovação.

## Direção técnica inicial

- Plataforma: aplicativo desktop Windows.
- Tecnologia preferencial: **WPF em .NET 8**; confirmação final após a análise do moodboard e dos requisitos de interação.
- Arquitetura de interface sugerida: MVVM, com separação entre Views, ViewModels, comandos, navegação, estilos e recursos visuais.
- O novo projeto visual deverá ter um nome coerente com a solução, preferencialmente `myspace.desktop`.
- Estilos compartilhados devem ficar em `ResourceDictionary`; cores, tipografia, espaçamentos, raios e sombras não devem ser repetidos diretamente nas telas.
- O frontend deve continuar funcional sem internet e ser preparado para publicação como executável local.

## Possibilidades a confirmar explicitamente

Os itens abaixo são apenas possibilidades de escopo e **não devem ser implementados até serem solicitados**:

- visualização de calendário mensal;
- navegação entre períodos e retorno rápido para “Hoje”;
- criação, edição, conclusão e exclusão de tarefas/eventos;
- diferenciação visual por assunto, tipo e status já existentes no domínio;
- painel ou modal de detalhes;
- estados de carregamento, lista vazia, validação e erro;
- atalhos e navegação por teclado adequados a um aplicativo desktop.

Funcionalidades não confirmadas pelo backend, como recorrência avançada, lembretes do Windows, sincronização externa ou múltiplos calendários, não fazem parte do escopo inicial.

## Critérios de qualidade visual

- Hierarquia clara entre data, compromissos e ações.
- Boa legibilidade em diferentes tamanhos de janela.
- Contraste e estados de foco visíveis.
- Componentes consistentes em todas as telas.
- Interface sem aparência genérica de controles WPF padrão; o moodboard orientará a personalidade visual.
- Animações, quando usadas, devem ser discretas e não prejudicar a resposta da aplicação.

## Direção visual definida pelo moodboard

### Conceito

A interface seguirá uma estética de **web pessoal dos anos 2000 + janela de desktop + scrapbook/papelaria kawaii**. O resultado deve transmitir uma página pessoal montada e decorada pela própria usuária, sem perder a legibilidade necessária para um calendário de uso diário.

As referências visuais servem somente para definir estilo. Painéis, menus, botões, listas, chats, perfis e outros elementos que aparecem nelas **não passam automaticamente a fazer parte da aplicação**.

### Linguagem visual

- Rosa vivo como cor de destaque, apoiado por rosa-bebê, branco e azul-claro.
- Molduras finas e coloridas inspiradas em janelas antigas de computador.
- Barras de título, quando solicitadas no layout, com aparência de pequenas janelas sobrepostas.
- Mistura controlada de superfícies translúcidas, papéis claros, linhas de caderno e padrões delicados.
- Cantos pouco ou moderadamente arredondados; evitar a aparência excessivamente lisa e corporativa de aplicativos modernos.
- Sombras curtas, contornos visíveis e pequenas variações de camada para criar efeito de colagem.
- Elementos decorativos pequenos — estrelas, corações, notas musicais, flores, selos ou adesivos — somente nos lugares que forem aprovados ao definir cada tela.
- Tipografia principal muito legível para datas e conteúdo; títulos podem usar uma fonte mais expressiva, retrô ou arredondada, desde que a fonte escolhida seja aprovada antes da inclusão.
- Densidade visual inspirada nas referências, mas com áreas de respiro ao redor do conteúdo funcional.

### Materiais visuais a serem fornecidos depois

Nenhum destes materiais será gerado ou escolhido automaticamente. O frontend apenas preparará os encaixes:

- **Imagem principal:** área de destaque com recorte configurável, caso seja solicitada em uma tela.
- **Imagem secundária:** espaço menor semelhante a foto, polaroid ou cartão.
- **Textura de fundo:** arquivo JPG/PNG repetível ou ampliável, com controle de opacidade.
- **Textura de papel:** arquivo para superfícies de conteúdo, separado do fundo geral.
- **Faixa ou banner:** área horizontal com proporção definida no layout.
- **Adesivos decorativos:** arquivos PNG transparentes posicionados apenas nos locais aprovados.
- **Ícones:** arquivos ou biblioteca escolhidos posteriormente; não serão substituídos por imagens geradas.

Cada encaixe visual deverá usar um arquivo facilmente substituível em `Assets`, sem exigir alterações na estrutura da tela. Enquanto o material definitivo não existir, será mostrado um placeholder neutro identificado no ambiente de desenvolvimento.

### Regras para os placeholders

- Preservar a proporção definida para cada encaixe.
- Permitir troca simples do arquivo por meio de recursos do WPF.
- Documentar dimensões e formato recomendados.
- Definir por encaixe se a imagem será preenchida com corte, ajustada integralmente ou repetida como textura.
- Não exibir texto técnico de placeholder na versão final do executável.
- Não embutir nenhuma das imagens do moodboard como recurso da aplicação; elas são apenas referências.

### Limites estéticos

- A decoração não pode esconder datas, comprometer contraste ou reduzir a área útil do elemento solicitado.
- Não copiar marcas, personagens, fotografias ou artes presentes nas referências.
- Não transformar a estética em autorização para criar widgets ou funções adicionais.
- Não implementar automaticamente todos os recursos visuais descritos acima; cada tela usará apenas os que forem definidos pela usuária.

## Material necessário para fechar o layout

Enviar as imagens do moodboard e, se possível, indicar em cada uma o que mais interessa:

- estrutura/layout;
- paleta de cores;
- tipografia;
- estilo dos cards e calendário;
- ícones e ilustrações;
- menus, painéis, modais ou animações.

Também é útil informar se alguma imagem representa algo que **não** deve ser copiado. As referências serão interpretadas somente como direção visual. Elas não autorizam a inclusão de elementos ou funcionalidades que não tenham sido descritos explicitamente.

## Entregável após o moodboard

Depois da análise das imagens, este documento deverá receber:

1. conceito visual consolidado;
2. mapa das telas e navegação;
3. wireframe da janela principal;
4. especificação dos componentes e seus estados;
5. tokens de design (cores, fontes, espaçamentos, raios e elevação);
6. regras de responsividade para redimensionamento da janela;
7. plano de implementação do projeto WPF, mantendo o backend intacto.

## Decisões pendentes

- Confirmação de WPF como tecnologia final.
- Tratamento do projeto existente `WinFormsApp1`.
- Tema claro, escuro ou ambos.
- Janela principal, tamanho mínimo e comportamento de redimensionamento.
- Fluxo exato de criação e edição dos itens.
- Necessidade de visualizações semanal, diária e agenda, além da mensal.
- Forma de empacotamento e instalação do executável.

