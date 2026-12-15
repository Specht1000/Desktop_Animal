# Próximos passos

Anotações dos pedidos, com o que já foi feito e o que falta.

## Já feito

- Código C# na pasta `app/` (`shared/` = lógica comum, `windows/` = app nativo, `cross/` = Mac e Linux).
- Testes automatizados (`dotnet test tests`) e CI no GitHub para Windows, Linux e macOS.
- Primeira abertura só com o Simba (Shih Tzu) e o Luke (Pug).
- Só uma cópia do app aberta por vez.
- **Cor livre:** na lista de cores, a última opção é "Cor personalizada", com um campo de código hex (`#RRGGBB`) e uma grade de 60 cores para clicar.
- **Mais idiomas:** português, inglês, espanhol, francês, alemão e italiano.
- **Chapéus:** festa, cartola, coroa, Papai Noel e palha. Dá para trocar o chapéu de um pet que já está na tela (**Atualizar selecionado**).
- **Petiscos e bolinha:** no menu do ícone, "Dar um petisco" e "Jogar uma bolinha". O petisco cai do alto da tela, o cachorro mais próximo corre até ele, come e mostra o nome com um coração. A bolinha quica e rola, e o cachorro corre atrás e pula para pegá-la.

- **Instalador (Windows):** `DesktopAnimalSetup.exe` instala sem administrador em `%LocalAppData%\Programs\DesktopAnimal`. A pessoa escolhe se quer atalho na área de trabalho, atalho no menu Iniciar, abrir junto com o Windows e abrir ao terminar. Também cria o item em "Aplicativos instalados" para desinstalar.
- **Nomes de raças e cores traduzidos** nos seis idiomas.
- **Comida e água (v2):** no menu do ícone, "Encher a tigela de comida" e "Encher a tigela de água" (uma de cada, e escolher de novo enche). A tigela cai, fica no chão com 5 porções e vai esvaziando; "Guardar as tigelas" tira. De tempos em tempos (comida a cada 1,5 a 3 minutos, água a cada 1 a 2) um cachorro com fome ou sede vai andando até a tigela mais próxima que ainda tem porção e fica sentado ali enquanto toma uma porção. Não há desenho de comer ou beber, então ele só senta (veja abaixo).
- **Comportamento por raça:** cada raça tem uma tendência de energia (pelo tamanho) e de sono (focinho achatado dorme mais), com base em estudos publicados. Está explicado no README ("How the breeds behave"), com as fontes e o limite dessa base: a raça explica só cerca de 9% do comportamento de um cachorro. Se aparecerem estudos por raça (por exemplo, atividade medida em Shih Tzu e Pastor Alemão separadamente), troque a fórmula de `Breed.Energy` por valores medidos.
- **Limite de 12 pets** na tela (cada um guarda cerca de 9 MB de quadros), e cachorros parados não são redesenhados.
- **Várias telas:** os cachorros (e a bolinha) atravessam de uma tela para a outra quando as telas se encostam de lado. Se as telas têm alturas diferentes, o cachorro "sobe" ou "desce" para o chão da tela em que entrou.

## Versão 2 (planejado)

- **Brincadeira entre eles:** o `Brain` hoje só enxerga o mouse e os brinquedos. Precisa enxergar os outros cachorros: parar perto de outro, se cheirar, correr um atrás do outro (pega-pega) e dormir juntos. Comece pelo pega-pega e pelo dormir junto, que usam as animações que já existem.
- **Reações:** reagir ao que o usuário faz, por exemplo ficar de olho quando o mouse fica parado em cima, dormir quando o computador fica um tempo sem uso, acordar com um barulho, comemorar quando o relógio bate uma hora cheia. Em Windows dá para ler o tempo sem uso com `GetLastInputInfo`.
- **Outros pets:** gatos primeiro (a estrutura `res/<animal>/<raça>/` e o campo "Animal" da janela já existem), depois coelhos e passarinhos. Cada animal novo precisa das 12 animações em sprites; o comportamento pode ser o mesmo, com ajustes de velocidade.

## A fazer

### Estilos de arte (realista, caricato, pixel art)

- Estrutura: `res/dog/<raça>/<estilo>/`, e um campo "Estilo" na janela de escolha.
- **Nesta sessão não há gerador de pixel art**, então as folhas novas precisam vir de você, no mesmo formato (8 colunas, 6 linhas, fundo transparente, mesmas poses na mesma ordem).
- Alternativa sem desenhos novos: um filtro "pixelado" (reduzir o tamanho e a paleta em tempo de execução). É rápido de fazer, mas não substitui pixel art feita à mão.
- Ao pedir o estilo de um artista específico, prefira descrever o visual (paleta, contorno, tamanho do pixel) a copiar o trabalho de alguém.

### Chamar um artista ou ilustrador para os sprites

Para o projeto crescer (outros estilos, gatos, mais raças, poses que faltam), o melhor caminho é contratar alguém que desenhe.

- **Onde procurar:** comunidades de pixel art (Pixel Joint, r/PixelArt), itch.io (aba de artistas), Twitter/X e Bluesky com a hashtag #pixelart, ArtStation, Workana ou 99Freelas para quem quer trabalhar por encomenda no Brasil.
- **O que enviar no briefing:**
  - uma folha atual (por exemplo `tools/sheets/golden.png`) como exemplo do formato;
  - a lista das 12 animações e quantos quadros cada uma precisa (o README tem a tabela);
  - tamanho do desenho, fundo transparente, cachorro virado para a direita;
  - as raças e os estilos desejados.
- **Combinar por escrito:** preço por raça ou por folha, prazo, quantas revisões, quem fica com os direitos e se o artista pode ser creditado. Como o projeto é MIT e público, o artista precisa autorizar o uso dos desenhos no repositório (por exemplo, uma licença própria para a pasta `res/`).
- **Dica:** peça primeiro uma raça de teste, para confirmar que a folha entra no cortador (`tools/Slicer.cs`) sem ajuste.

### Comer e beber (precisa de sprite novo)

Hoje o cachorro só senta perto da tigela. Para ficar bom, cada raça precisa de uma animação `eat` (cabeça baixa na tigela, mexendo a boca) e, se o artista quiser, `drink`. No código é um estado novo no `Brain` (ao chegar na tigela, em `GoToBowl`) com essas animações na lista obrigatória do README e do `tools/Slicer.cs`. A tigela tem 6 linhas de pixel desenhadas em código (`Toy.BowlArts`) e pode virar PNG quando houver um artista.

### Apoiar na parede (precisa de sprite novo)

Quando o cachorro chega na borda de uma tela que não tem outra ao lado, ele poderia parar e se apoiar na parede com as patinhas.

- **Precisa de desenho:** uma animação nova por raça (por exemplo `wall`, virado para a parede, de pé com as patas dianteiras no alto). Mande para o artista junto com as outras poses que faltam.
- **Código:** estado novo `Wall` no `Brain` (hoje ele só vira de lado ao bater na borda, em `Tick`), tocar a animação ao chegar na borda quando não há tela vizinha (`Brain.Span` já diz onde estão as paredes) e acrescentar `wall` na lista de animações obrigatórias do README e do `tools/Slicer.cs`.
- **Atenção:** a janela do cachorro é virada para a esquerda ou para a direita, então a pose precisa ficar certa nos dois lados.

### Melhorias nos chapéus

- Nos quadros em que o cachorro rola de barriga para cima, o chapéu fica flutuando em cima do corpo. Dá para esconder o chapéu nesses quadros ou marcar a posição da cabeça à mão.
- Mais acessórios: óculos, laços, gravatas. A mesma estrutura serve (`app/shared/Accessories.cs`).

### Idiomas

- Japonês, chinês e coreano precisam de uma fonte com esses caracteres (a fonte embutida no app de Mac e Linux não os tem).

### Ideias para deixar mais legal

- **Subir nas janelas:** andar em cima da barra de título das janelas abertas.
- **Sons opcionais:** latido e ronco, desligados por padrão.
- **Tamanho ajustável** e botão "esconder todos" para reuniões.
- Mais brinquedos (osso para roer, frisbee) e vários petiscos ao mesmo tempo.

## Como enviar o projeto ou usar em outro PC

- **Windows:** mande o `DesktopAnimalSetup.exe` (cerca de 45 MB, gerado pelo `build.bat`): é só abrir, escolher os atalhos e clicar em Instalar. Se preferir, o `DesktopAnimal.exe` sozinho também funciona, sem instalar nada. Funciona no Windows 10 e 11. Como o arquivo não é assinado, o Windows pode mostrar o aviso do SmartScreen: "Mais informações" e depois "Executar assim mesmo". Envie só para quem confia em você.
- **Para baixar de um site:** no GitHub, abra *Releases*, *Create a new release*, crie uma tag (por exemplo `v1.0`) e anexe os executáveis. O link da release é o que você compartilha.
- **Mac e Linux:** os executáveis saem prontos em cada execução da aba *Actions* (seção *Artifacts*, precisa estar logado no GitHub). Para qualquer pessoa baixar, anexe-os na release também. As instruções de abertura estão no README.
- **Quem quiser o código:** `git clone` e siga o README.
- Os pets salvos não vão junto: ficam na pasta de dados de cada usuário, então a outra pessoa começa com o Simba e o Luke.
