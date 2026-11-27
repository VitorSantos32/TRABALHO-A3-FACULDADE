# ZYREX — Assistente de Mira para Acessibilidade Motora em Jogos FPS

> **Entrega 3: Protótipo Funcional**  
> **Disciplina:** Estruturas Matemáticas e Computação Gráfica  
> **Instituição:** Universidade Salvador (UNIFACS)  
> **Alunos:** Vitor Santos e Pedro Nascimento  
> **Tecnologias:** C# (.NET 8.0 Windows), WPF, DirectML, DirectX 11 (Vortice DXGI), ONNX Runtime  
> **Versão:** v4.1.0 (Protótipo para avaliação local)

---

## 1. Sobre o Projeto e Motivação

O **ZYREX** é o nosso projeto prático para a disciplina de **Estruturas Matemáticas e Computação Gráfica**. A proposta surgiu da vontade de aplicar os conceitos vistos em sala de aula (transformações geométricas, matrizes, cálculo e indução) em um problema real: a **acessibilidade motora em jogos eletrônicos**, especialmente títulos de FPS (tiro em primeira pessoa).

Jogadores que possuem limitações motoras, tremores involuntários nas mãos, espasticidade ou dores por esforço repetitivo (LER/DORT) têm grande dificuldade para realizar microajustes rápidos com o mouse. O ZYREX atua como um estabilizador e assistente visual:
1. **Captura da tela em tempo real:** Lê a região central do monitor diretamente da memória de vídeo (VRAM) usando duplicação de tela do DirectX (DXGI), sem alterar a memória do jogo.
2. **Identificação por Visão Computacional:** Processa os quadros através de uma rede neural YOLOv8 acelerada na GPU via DirectML para detectar alvos em tela.
3. **Estabilização cinemática:** Converte o sinal bruto da detecção em um movimento suave para o cursor, filtrando tremores por meio de equações diferenciais discretizadas, médias móveis exponenciais (EMA) e acumulador sub-pixel.

---

## 2. Requisitos para Executar o Projeto

Como o projeto processa visão computacional e gráficos em tempo real, recomendamos executar em uma máquina com placa de vídeo dedicada:

* **Sistema Operacional:** Windows 10 (versão 19041 ou superior) ou Windows 11 (64 bits).
* **SDK / Runtime:** .NET 8.0 SDK (ou *.NET Desktop Runtime 8.0* instalado).
* **Placa de Vídeo (GPU):** Qualquer GPU com suporte a **DirectX 11** e **DirectML** (testamos em GPUs NVIDIA GTX/RTX e AMD Radeon).
* **Memória RAM:** Mínimo de 8 GB.
* **Ambiente de Desenvolvimento:** Visual Studio 2022 (com a carga de trabalho de *Desenvolvimento para desktop com .NET* selecionada).

---

## 3. Estrutura das Pastas do Projeto

Organizamos os arquivos da solução de forma modular para separar a lógica de captura, inferência matemática e interface visual:

```text
VSAI_Projeto_Bruto_V4.1.0/
├── README.md                           <- Este documento de apresentação e documentação técnica
├── build.ps1 / pack.ps1                <- Scripts PowerShell que usamos para compilação rápida
│
├── models/                             <- Modelos neurais locais que treinamos/otimizamos
│   ├── ZYREX-V3.onnx                   <- Modelo YOLOv8 balanceado (inferência via DirectML)
│   └── ZYREX-V4.onnx                   <- Modelo com foco em maior precisão a longas distâncias
│
├── dist/                               <- Pasta de saída dos binários compilados
│
└── VSAI/                               <- Pasta da solução em C#
    ├── Zyrex.sln                       <- Solução para abrir no Visual Studio 2022
    └── VSAI/
        ├── Zyrex.csproj                <- Configurações do .NET 8, DirectML e pacotes NuGet
        ├── App.xaml / App.xaml.cs      <- Ciclo de vida da aplicação WPF
        ├── MainWindow.xaml / .cs       <- Interface principal do usuário e controles do HUD
        │
        ├── AILogic/                    <- Núcleo de computação gráfica e visão computacional
        │   ├── AIManager.cs            <- Loop principal que sincroniza captura, inferência e mira
        │   ├── CaptureManager.cs       <- Captura de tela em baixa latência com Vortice DXGI / D3D11
        │   ├── OnnxModelSessionFactory.cs <- Inicialização da sessão ONNX via GPU (DirectML)
        │   ├── PredictionFilter.cs     <- Decodificação dos tensores, cálculo de caixas e FOV
        │   ├── TargetLockSelector.cs   <- Trava de alvo com tolerância temporal a oclusão
        │   └── MathUtil.cs             <- Funções auxiliares matemáticas e conversão de memória
        │
        ├── InputLogic/                 <- Controle cinemático do mouse
        │   ├── MouseManager.cs         <- Cinemática contínua, ganho suave e correção sub-pixel
        │   └── InputBindingManager.cs  <- Gerenciador de atalhos e teclas de acionamento
        │
        ├── Class/                      <- Configurações e estados da interface
        │   └── AimSettings.cs          <- Leitura centralizada dos sliders e toggles da UI
        │
        └── UISections/                 <- Componentes visuais e menus customizados em WPF
```

---

## 4. Passo a Passo: Como Compilar e Rodar Localmente

Para rodar o projeto na máquina local do professor ou avaliador:

1. **Abrir a Solução:**
   - Entre na pasta `VSAI/` e abra o arquivo `Zyrex.sln` no **Visual Studio 2022**.
2. **Definir a Arquitetura:**
   - No topo do Visual Studio, defina a configuração como **Release** (ou **Debug**) e a plataforma obrigatoriamente como **x64** (necessário para as DLLs nativas do DirectX e DirectML).
3. **Restaurar os Pacotes:**
   - Clique com o botão direito na Solução no *Gerenciador de Soluções* e escolha **Restaurar Pacotes do NuGet** (o projeto usa `Microsoft.ML.OnnxRuntime.DirectML` e `Vortice.Direct3D11`).
4. **Verificar os Modelos:**
   - Confirme que os arquivos `ZYREX-V3.onnx` ou `ZYREX-V4.onnx` estão presentes na pasta `models/`.
5. **Executar:**
   - Pressione `F5` ou clique em **Iniciar Depuração**. O aplicativo abrirá a tela inicial de calibração e em seguida a interface gráfica principal.
6. **Autenticação — Chaves de Licença para Avaliação:**
   - Na tela inicial, insira uma das chaves abaixo (licenças vitalícias reservadas para os avaliadores):

   | Avaliador    | Chave de Licença |
   |--------------|------------------|
   | Professor 1  | `hiGWWf1J`       |
   | Professor 2  | `Bw72tXSa`       |

---

## 5. Parâmetros Calibrados na Interface

Durante nossos testes práticos com o protótipo, definimos um conjunto de parâmetros recomendados para demonstrar o melhor equilíbrio entre suavidade e resposta:

* **Tecla de Mira (`Aim Keybind`):** `XButton2` (Botão lateral do mouse). Escolhemos essa tecla porque facilita o acionamento para pessoas que sentem dores ou fadiga nos dedos indicador e médio.
* **Sensibilidade (`Mouse Sensitivity`):** `66`. Valor que proporciona um ganho de interpolação ideal, puxando o cursor para o alvo de forma progressiva, sem trancos.
* **Alinhamento (`Aiming Alignment`):** `Cabeça` (`Top`). Posiciona o alvo na extremidade superior da caixa delimitadora do adversário.
* **Deslocamento Y (`Y Offset`):** `-34.0`. Ajuste fino vertical em pixels sobre a coordenada da cabeça, compensando pequenas variações anatômicas.
* **Confiança Mínima (`AI Minimum Confidence`):** `45%` (`0.45`). Limiar de corte que descobrimos ser o ideal para evitar detecções falsas no cenário sem perder o alvo de vista.
* **Modo Spray (`Spray Mode`):** `Ativado`. Realiza cliques automáticos cadenciados enquanto a tecla é segurada, evitando que o usuário precise clicar repetidamente.
* **StreamGuard:** `Ativado`. Utiliza a API do Windows (`SetWindowDisplayAffinity`) para deixar o HUD do ZYREX transparente em gravações de tela (OBS/Discord), mantendo a área limpa para o jogador.
* **Focus Display:** `Display_1`. Seleciona qual monitor físico a duplicação DXGI deve monitorar.

---

## 6. Onde e Como Usamos a Matemática da Disciplina

Nesta seção, explicamos como os três pilares teóricos cobrados na disciplina de **Estruturas Matemáticas e Computação Gráfica** foram aplicados no nosso código:

### 6.1. Álgebra Linear e Computação Gráfica

#### A) Coordenadas Homogêneas e Translações 2D
O modelo de visão computacional gera coordenadas normalizadas no intervalo $[0, 1]$. Para projetar esses pontos nas dimensões reais da tela do usuário, utilizamos a representação clássica em **coordenadas homogêneas** $[x, y, 1]^T$:

$$\begin{bmatrix} x_{\text{tela}} \\ y_{\text{tela}} \\ 1 \end{bmatrix} = \begin{bmatrix} S_x & 0 & T_x \\ 0 & S_y & T_y \\ 0 & 0 & 1 \end{bmatrix} \begin{bmatrix} x_{\text{norm}} \\ y_{\text{norm}} \\ 1 \end{bmatrix}$$

Em que $S_x$ e $S_y$ são os fatores de escala calculados pela razão entre a resolução do monitor e a resolução de entrada da rede (`IMAGE_SIZE`). No cálculo da ordenada final em `AIManager.cs`, o parâmetro de **Deslocamento Y** ($-34.0$) entra como uma translação vertical pura:

$$y_{\text{final}} = (y_{\text{base}} + y_{\text{ajuste}}) \cdot S_y - Y_{\text{offset}}$$

O sinal de subtração foi adotado para corrigir o sentido invertido do eixo Y padrão das janelas do Windows (onde o zero fica no topo e cresce para baixo).

#### B) Tensores e Convoluções
A captura de tela em `CaptureManager.cs` transforma os pixels da GPU em um tensor de entrada com dimensões $[1, 3, H, W]$. Cada camada da rede neural executa convoluções discretas 2D com matrizes de pesos (kernels) para extrair características de borda, contraste e silhueta humana:

$$\mathbf{Y}_{c, i, j} = \sum_{k=0}^{C-1} \sum_{u=-K_h}^{K_h} \sum_{v=-K_w}^{K_w} \mathbf{X}_{k, i+u, j+v} \cdot \mathbf{W}_{c, k, u, v} + \mathbf{B}_c$$

Para não sobrecarregar a CPU com alocações temporárias a cada quadro, implementamos tabelas de conversão direta (*Lookup Table* - LUT) em código C# não-gerenciado (`unsafe`), acelerando a normalização dos valores de cor de $[0, 255]$ para $[0.0, 1.0]$.

---

### 6.2. Indução Matemática e Relações de Recorrência

#### A) Suavização por Média Móvel Exponencial (EMA)
Para evitar que o cursor fique "tremendo" com pequenas variações frame a frame da detecção, usamos uma relação de recorrência de primeira ordem:

$$S_t = \alpha Y_t + (1 - \alpha) S_{t-1}, \quad \text{com } \alpha \in (0, 1]$$

Onde $Y_t$ é a medição bruta do quadro atual e $S_{t-1}$ é a posição suavizada do quadro anterior. 

**Demonstração por Indução da Solução Fechada:**  
Queremos provar que a fórmula geral expressa a soma ponderada de todo o histórico:
$$S_t = \alpha \sum_{i=0}^{t-1} (1 - \alpha)^i Y_{t-i} + (1 - \alpha)^t S_0$$

1. **Caso Base ($t = 1$):**  
   $$S_1 = \alpha (1 - \alpha)^0 Y_1 + (1 - \alpha)^1 S_0 = \alpha Y_1 + (1 - \alpha) S_0$$  
   A igualdade é verdadeira pela própria definição da recorrência.

2. **Hipótese de Indução:** Assumimos válida para $t = k$:  
   $$S_k = \alpha \sum_{i=0}^{k-1} (1 - \alpha)^i Y_{k-i} + (1 - \alpha)^k S_0$$

3. **Passo Indutivo ($t = k + 1$):**  
   Aplicando a regra de recorrência para $k + 1$:  
   $$S_{k+1} = \alpha Y_{k+1} + (1 - \alpha) S_k$$  
   Substituindo a hipótese de indução:  
   $$S_{k+1} = \alpha Y_{k+1} + (1 - \alpha) \left[ \alpha \sum_{i=0}^{k-1} (1 - \alpha)^i Y_{k-i} + (1 - \alpha)^k S_0 \right]$$  
   $$S_{k+1} = \alpha Y_{k+1} + \alpha \sum_{i=0}^{k-1} (1 - \alpha)^{i+1} Y_{k-i} + (1 - \alpha)^{k+1} S_0$$  
   Fazendo a substituição do índice $j = i + 1$:  
   $$S_{k+1} = \alpha \sum_{j=0}^{k} (1 - \alpha)^j Y_{k+1-j} + (1 - \alpha)^{k+1} S_0 \quad \blacksquare$$

Isso comprova matematicamente que o peso das medições mais antigas diminui de forma exponencial pelo fator $(1 - \alpha)^t$, garantindo que ruídos pontuais sejam filtrados sem causar atraso excessivo.

#### B) Trava de Alvo com Janela de Tolerância Temporal (160 ms)
Em `TargetLockSelector.cs`, caso o alvo sofra uma oclusão rápida (ex: passe atrás de um poste ou caixa), a lógica não descarta a mira imediatamente. Usamos a relação:

$$\vec{P}(t) = \vec{P}_{\text{último}} + \vec{v}_{\text{estimada}} \cdot \Delta t, \quad \text{válido enquanto } (t - t_{\text{visto}}) \le 160\text{ ms}$$

Essa tolerância temporal foi calculada para manter a mira estável pelo tempo médio de uma oclusão transitória sem perder o engajamento.

---

### 6.3. Cálculo Diferencial e Cinemática da Mira

#### A) Aproximação de Velocidade Instantânea por Limite
Para estimar o vetor de deslocamento do adversário, o sistema calcula a derivada aproximada da posição em relação ao tempo decorrido ($\Delta t$):

$$\vec{v}(t) \approx \frac{\Delta \vec{x}}{\Delta t} = \frac{\vec{x}(t) - \vec{x}(t - \Delta t)}{\Delta t}$$

#### B) Equação Diferencial para Ganho Independente de FPS
Um problema comum em jogos é que a taxa de quadros (FPS) oscila bastante. Se o passo de mira fosse fixo por frame, a mira ficaria mais rápida em 144 FPS e lenta em 60 FPS. 

Para resolver isso em `MouseManager.cs`, modelamos a aproximação através da equação diferencial linear de amortecimento:

$$\frac{d\vec{e}}{dt} = -k \vec{e}(t) \implies \vec{e}(t) = \vec{e}_0 \cdot e^{-k t}$$

Discretizando para o intervalo de tempo $\Delta t$ medido por um cronômetro de alta precisão (`Stopwatch`), o ganho percentual da sensibilidade é:

$$\text{Ganho}(\Delta t) = 1.0 - e^{-(\text{Sensibilidade} \cdot 0.105) \cdot \Delta t}$$

Com isso, a velocidade de deslocamento da mira se mantém uniforme em qualquer monitor e taxa de atualização.

#### C) Zona Morta ($\epsilon$-vizinhança) e Acumulador Sub-Pixel
Para evitar que o cursor fique tremulando quando já está em cima do alvo, aplicamos uma zona morta circular com raio de 6 pixels:

$$\Delta \vec{x}_{\text{passo}} = \begin{cases} \vec{0}, & \text{se } \|\vec{e}\| \le 6.0\text{ px} \\ \vec{e} \cdot \text{Ganho}(\Delta t), & \text{se } \|\vec{e}\| > 6.0\text{ px} \end{cases}$$

Além disso, como o Windows só aceita comandos inteiros de movimentação de mouse ($\mathbb{Z}^2$), calculamos a parte fracionária residual e a acumulamos para o frame seguinte:

$$\text{PassoInteiro} = \lfloor \Delta x + R_{\text{acumulado}} \rfloor$$
$$R_{\text{acumulado}} \leftarrow (\Delta x + R_{\text{acumulado}}) - \text{PassoInteiro}$$

Isso garante que pequenos deslocamentos calculados matematicamente não se percam pelo arredondamento.

---

## 7. Conclusão da Equipe

Este protótipo representou para nós um desafio prático de como integrar teoria e código real. Conseguimos comprovar que conceitos de Álgebra Linear, Cálculo e Estruturas Matemáticas são a base fundamental de qualquer sistema de visão computacional e interação gráfica interativa, permitindo construir uma ferramenta funcional voltada para a inclusão e o bem-estar de jogadores com necessidades motoras especiais.
