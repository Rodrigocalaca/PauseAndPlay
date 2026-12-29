# PauseAndPlay

Pausa e continua o vídeo do notebook e controla o volume por voz. Funciona offline: o áudio não sai do computador.

## Como usar

1. Abra o `PauseAndPlay.exe`. A janela mostra o conteúdo que está tocando e o último comando.
2. Diga um dos comandos:

| Comando | O que faz |
| --- | --- |
| **"Zed, pausar"** / **"Zed, continuar"** | Pausa ou continua o vídeo |
| **"Zed, aumentar volume"** / **"Zed, diminuir volume"** | Muda o volume em 10 pontos |
| **"Zed, aumentar volume mais vinte"** | Muda o volume no valor dito, de 1 a 100 |
| **"Zed, volume máximo"** / **"Zed, volume médio"** | Volume em 100% ou 50% |
| **"Zed, mutar"** / **"Zed, desmutar"** | Liga ou desliga o mudo. Também vale "silenciar" e "ativar som" |

O volume é o geral do Windows. Diga o número logo depois de "volume", sem pausa. Valores de 10 em 10 são os mais fáceis
de reconhecer; se o app não entender o número, não faz nada.

"Zed" pode ser dito como "zédi"; só "Zé" não vale. Se não funcionar de primeira, repita.

Para continuar ouvindo sem a janela na frente, **minimize**. Fechar no **X** encerra o app por completo.

O título do conteúdo é o que o player informa ao Windows. Alguns informam só o nome do site, ou nada.

**Microfone:** o som da série atrapalha o reconhecimento. Use um microfone perto do sofá, não o do notebook ao lado da TV.

**Players:** funciona com os que aparecem nos controles de mídia do Windows (Chrome, Edge, Firefox etc.).
Se nenhum aparecer, o app envia a tecla play/pause, que alterna entre pausar e continuar.

## Desenvolvimento

Requer o SDK do .NET 10. O primeiro build baixa o modelo de voz (31 MB) para `models/`.

```
dotnet test
dotnet publish src/PauseAndPlay -c Release -o publish
```

Para testar uma gravação (WAV 16 kHz, 16 bits, mono) sem microfone:

```
PauseAndPlay.exe --testar-wav entrada.wav saida.txt
```

As palavras aceitas ficam em `src/PauseAndPlay/CommandInterpreter.cs` e precisam existir no vocabulário do modelo.

Usa [Vosk](https://alphacephei.com/vosk/) com o modelo `vosk-model-small-pt-0.3` e [NAudio](https://github.com/naudio/NAudio).
