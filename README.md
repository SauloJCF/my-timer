# MyTimer

Timer desktop compacto para Windows (.NET 8 / WPF), sempre à frente das demais aplicações (exceto quando minimizado).

## Funcionalidades

- **Janela flutuante compacta**: ocupa pouco espaço na tela, arrastável clicando em qualquer área livre do card.
- **Sempre no topo**: fica acima das demais janelas e cede foco normalmente ao minimizar para a barra de tarefas (mostrando o tempo restante no título da janela).
- **Configuração completa**:
  - Duração do exercício em segundos (`1` a `3600`)
  - Descanso entre exercícios em segundos (`0` a `3600` — com `0`, pula o descanso)
  - Quantidade de exercícios (`1` a `99`)
- **Alertas sonoros configuráveis** (sintetizados em PCM/WAV, sem arquivos externos):
  - **4 perfis de som** selecionáveis nas configurações com botão de pré-visualização: *Moderno*, *Sino / Boxe*, *Retrô (8-bit)* e *Suave (Zen)*
  - Som ao iniciar o treino
  - Contagem regressiva (`3, 2, 1`) ao finalizar cada exercício
  - Som de transição ao entrar no descanso
  - Contagem regressiva (`3, 2, 1`) no descanso pouco antes do próximo exercício + som de início do próximo exercício
  - Som comemorativo exclusivo ao concluir o último exercício
- **Configurações salvas**: salva múltiplos presets nomeados (já inclui *Treino Rápido*, *Tabata* e *HIIT 40/20*) e restaura automaticamente a última configuração e posição da janela em `%AppData%\MyTimer\settings.json`.

## Atalhos de teclado

- `Espaço`: Iniciar / Pausar / Continuar
- `R`: Reiniciar
- `M`: Silenciar / Ativar som
- `Esc`: Fechar painel de configurações

## Como compilar e executar

```powershell
# Compilar a solução
dotnet build MyTimer.sln -c Release

# Executar o aplicativo
.\src\MyTimer.App\bin\Release\net8.0-windows\MyTimer.exe

# Executar os testes automatizados
.\tests\MyTimer.Tests\bin\Release\net8.0\MyTimer.Tests.exe
```
