# Próximos passos

Anotações dos pedidos de 15/12/2026, com um plano curto para cada um e as respostas às perguntas.

## Já feito

- Código C# na pasta `app/` (`shared/` = lógica comum, `windows/` = app nativo, `cross/` = Mac e Linux).
- Testes automatizados (`dotnet test tests`) e CI no GitHub para Windows, Linux e macOS.
- Primeira abertura só com o Simba (Shih Tzu) e o Luke (Pug).

## A fazer

Ordem sugerida: do que dá mais resultado com menos trabalho para o mais trabalhoso.

### 1. Cor livre (matriz de cores ou código hex)

- Na janela de escolha: um botão "Personalizada", uma matriz de cores e um campo `#RRGGBB`.
- A cor escolhida vira o H, S e L de um `Coat`; no `pets.txt` a pelagem passa a ser o próprio `#RRGGBB`.
- Atenção: `Recolor.FromHsl` hoje só aceita matiz de 0 a 120 (tons de pelo). Para azul, rosa etc. precisa completar a conversão.
- Raças com branco: decidir se haverá uma segunda cor para as manchas.

### 2. Mais idiomas

- Hoje os textos são pares `Lang.T("pt", "en")`. Trocar por uma tabela de textos por idioma, com o inglês como reserva.
- Candidatos: espanhol, francês, alemão, italiano. Japonês e chinês precisam conferir a fonte no Linux.
- Os nomes de raças e cores (`Coats.cs`) também entram na tabela.

### 3. Acessórios (chapéus, óculos, laços)

- Cada acessório é um PNG em `res/acc/`, desenhado por cima do cachorro.
- O difícil é a posição da cabeça, que muda em cada quadro (deitado, pulando, rolando). Precisa de um ponto de ancoragem por quadro: calcular automaticamente e corrigir à mão onde ficar torto.
- Começar com um chapéu e duas raças para ver se fica bom.

### 4. Estilos de arte (realista, caricato, pixel art)

- Estrutura: `res/dog/<raça>/<estilo>/`, e um campo "Estilo" na janela de escolha.
- Sobre gerar os desenhos: **nesta sessão não há gerador de pixel art**, então as folhas novas precisam vir de você, no mesmo formato (8 colunas, 6 linhas, fundo transparente, mesmas poses na mesma ordem).
- Alternativa sem desenhos novos: um filtro "pixelado" (reduzir o tamanho e a paleta em tempo de execução). É rápido de fazer, mas não substitui pixel art feita à mão.
- Ao pedir o estilo de um artista específico, prefira descrever o visual (paleta, contorno, tamanho do pixel) a copiar o trabalho de alguém.

## Ideias para deixar mais legal

- **Carinho e petiscos:** clicar com um osso, o cachorro vai até ele e come.
- **Bolinha:** jogar uma bola e ele buscar.
- **Interação entre eles:** dormir juntos, se cheirar, brincar de pega.
- **Subir nas janelas:** andar em cima da barra de título das janelas abertas.
- **Sons opcionais:** latido e ronco, desligados por padrão.
- **Tamanho ajustável** e botão "esconder todos" para reuniões.
- **Iniciar com o Windows** (caixinha nas opções).
- **Gatos:** a estrutura `res/<animal>/<raça>/` já comporta.

## Como enviar o projeto ou usar em outro PC

- **Windows:** basta copiar o `DesktopAnimal.exe` (cerca de 45 MB). Funciona no Windows 10 e 11 sem instalar nada. Como o arquivo não é assinado, o Windows pode mostrar o aviso do SmartScreen: "Mais informações" e depois "Executar assim mesmo". Envie só para quem confia em você.
- **Para baixar de um site:** no GitHub, abra *Releases*, *Create a new release*, crie uma tag (por exemplo `v1.0`) e anexe os executáveis. O link da release é o que você compartilha.
- **Mac e Linux:** os executáveis saem prontos em cada execução da aba *Actions* (seção *Artifacts*, precisa estar logado no GitHub). Para qualquer pessoa baixar, anexe-os na release também. As instruções de abertura estão no README.
- **Quem quiser o código:** `git clone` e siga o README.
- Os pets salvos não vão junto: ficam na pasta de dados de cada usuário, então a outra pessoa começa com o Simba e o Luke.
