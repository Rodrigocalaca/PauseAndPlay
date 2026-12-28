# PauseAndPlay

Pausa e continua o vídeo do notebook por voz. Funciona offline: o áudio não sai do computador.

## Como usar

1. Abra o `PauseAndPlay.exe`. A janela mostra o conteúdo que está tocando e o último comando.
2. Diga **"Zed, pausar"** ou **"Zed, continuar"**.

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
