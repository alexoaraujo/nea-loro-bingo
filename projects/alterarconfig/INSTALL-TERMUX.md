# Android / Termux — execução gráfica do AlterarConfig

## Limitação importante

O Python instalado diretamente pelo Termux roda sobre Android/Bionic. As wheels oficiais PySide6 publicadas no PyPI são voltadas a Windows, macOS e Linux/glibc; não instale PySide6 no Python nativo do Termux esperando que a interface Qt abra. Use um Linux ARM64 com glibc dentro do Termux e encaminhe a janela por X11.

A persistência VB6 do Registro do Windows não existe no Android. O aplicativo entra em modo de demonstração, desativa o botão OK e não grava configurações. Portanto, no Termux é possível validar a interface, não configurar o Windows nem persistir os valores do legado.

## 1. Preparar Termux

Use Termux atualizado e instale:

```bash
pkg update && pkg upgrade
pkg install git proot-distro x11-repo
pkg install termux-x11-nightly
```

Instale também o aplicativo Android Termux:X11 compatível com a versão do pacote Termux:X11. Abra o aplicativo Termux:X11 uma vez.

## 2. Instalar Ubuntu ARM64 no proot

```bash
proot-distro install ubuntu
```

Inicie o servidor X11 no Termux:

```bash
termux-x11 :0 &
```

Entre no Ubuntu compartilhando o socket temporário:

```bash
proot-distro login ubuntu --shared-tmp
```

## 3. Preparar Qt/Python no Ubuntu

Dentro do Ubuntu:

```bash
apt update
apt install -y git python3 python3-venv python3-pip \
  libegl1 libgl1 libxkbcommon-x11-0 libxcb-cursor0 \
  libxcb-icccm4 libxcb-image0 libxcb-keysyms1 libxcb-randr0 \
  libxcb-render-util0 libxcb-xinerama0 libxcb-xfixes0 \
  libxcb-shape0 libxcb-sync1 libxcb-xkb1
```

Confirme arquitetura e glibc:

```bash
uname -m
ldd --version
```

O ambiente esperado é ARM64/aarch64 e glibc compatível com a wheel PySide6 instalada. Em caso de erro de wheel ou dependência nativa, pare; não tente compilar PySide6 no telefone como atalho.

## 4. Baixar e instalar o AlterarConfig

Ainda dentro do Ubuntu:

```bash
git clone --branch desktop/alterarconfig-pyside6 https://github.com/alexoaraujo/nea-loro-bingo.git
cd nea-loro-bingo/projects/alterarconfig
python3 -m venv .venv
. .venv/bin/activate
python -m pip install --upgrade pip
python -m pip install -e ".[dev]"
```

## 5. Executar com X11

```bash
export DISPLAY=:0
export QT_QPA_PLATFORM=xcb
python -m alterarconfig
```

Deixe o aplicativo Termux:X11 aberto. Se a janela não aparecer, confira se termux-x11 :0 continua ativo e se o Ubuntu foi iniciado com --shared-tmp.

## 6. Testes sem interface

```bash
cd ~/nea-loro-bingo/projects/alterarconfig
. .venv/bin/activate
QT_QPA_PLATFORM=offscreen python -m pytest -q
```

## O que pode ser validado no Termux

- carregamento da interface Qt;
- layout, campos e navegação visual;
- testes unitários e de lógica;
- execução em modo demonstração.

## O que não pode ser validado no Termux

- leitura/gravação no Registro do Windows;
- equivalência dinâmica com o executável VB6;
- integração real com SQL Server;
- persistência compatível do perfil LOTO/LOTOMANIA.

Para validar persistência e compatibilidade, execute a aplicação no Windows com um usuário de teste e dados sintéticos. Não use credenciais de produção. A aplicação não abre conexão SQL.
