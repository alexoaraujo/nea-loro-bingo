# Instalação e execução do AlterarConfig

O projeto é executado diretamente no Windows. No Android/Termux, a execução gráfica requer uma sessão X11 e um Linux ARM64 com glibc; o Python nativo do Termux usa Android/Bionic e não é compatível com as wheels Linux do PySide6. Veja `INSTALL-TERMUX.md`.

## Windows 10/11 — instalação

Abra PowerShell na pasta onde deseja manter o código:

```powershell
git clone --branch desktop/alterarconfig-pyside6 https://github.com/alexoaraujo/nea-loro-bingo.git
Set-Location nea-loro-bingo\projects\alterarconfig
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -e ".[dev]"
```

Se o PowerShell bloquear a ativação do ambiente virtual, execute apenas nesta janela:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\.venv\Scripts\Activate.ps1
```

## Executar

```powershell
python -m alterarconfig
```

## Verificar testes

```powershell
python -m pytest -q
```

## Abrir no Qt Designer

```powershell
pyside6-designer src\alterarconfig\ui\main_window.ui
```

## Persistência e compatibilidade

No Windows, o programa utiliza o Registro do usuário atual para reproduzir o armazenamento VB6. Faça primeiro um teste com perfil descartável. Não importe/exporte valores de senha e não use credenciais de produção. O programa não testa conexão SQL nem executa procedures. O campo de senha e a string de conexão seguem o formato legado, portanto trate o Registro como dado sensível.

A instalação não substitui o executável VB6 original. Mantenha uma cópia de segurança e não sobrescreva o executável legado.
