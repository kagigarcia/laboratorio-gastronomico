# Liga a demonstração e abre um link temporário para ela, pelo cloudflared (programa gratuito da Cloudflare, sem conta).
# O link muda a cada vez e para de funcionar quando a janela fecha. Só a demonstração: o sistema de verdade não abre por aqui.
param([int]$Porta = 5082, [int]$EsperaMinutos = 15, [switch]$SoNaJanela)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$raiz = Split-Path $PSScriptRoot
$log = Join-Path ([IO.Path]::GetTempPath()) "rede-solidaria-link-$PID.log"
$propria = Join-Path ([IO.Path]::GetTempPath()) "rede-solidaria-link-$PID.yml"
$tunel = $null; $sistema = $null

function Escrever($texto, $cor = 'Gray') { Write-Host "  $texto" -ForegroundColor $cor }
function Achar-Cloudflared {
    $env:Path = @($env:Path, [Environment]::GetEnvironmentVariable('Path', 'Machine'), [Environment]::GetEnvironmentVariable('Path', 'User')) -join ';'
    (Get-Command cloudflared.exe, "$env:ProgramFiles\cloudflared\cloudflared.exe", "${env:ProgramFiles(x86)}\cloudflared\cloudflared.exe" -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
}
# O nome do link já existe na internet? A pergunta vai direto a quem o publica, porque o Windows guardaria um "não existe" por um tempo.
# Responde sim, não ou nada, quando a rede bloqueia as duas perguntas.
function Testar-Nome($nome, $donos) {
    foreach ($dono in $donos) {
        try { return [bool](Resolve-DnsName $nome -Type A -Server $dono -DnsOnly -NoHostsFile -ErrorAction Stop | Where-Object IPAddress) }
        catch { if ($_.FullyQualifiedErrorId -like 'DNS_ERROR_RCODE_NAME_ERROR*') { return $false } }
    }
    # Rede que não deixa perguntar direto: vai pela consulta com https.
    try { return [bool](Invoke-RestMethod "https://cloudflare-dns.com/dns-query?name=$nome&type=A" -Headers @{ accept = 'application/dns-json' } -TimeoutSec 5).Answer } catch { return $null }
}
function Ler-Log { if (Test-Path $log) { [string](Get-Content $log -Raw -Encoding UTF8) } else { '' } }

try {
    $programa = Achar-Cloudflared
    if (-not $programa) {
        Escrever 'Falta o cloudflared, o programa gratuito da Cloudflare que cria o link. Ele não pede conta.' Yellow
        if (-not (Get-Command winget -ErrorAction SilentlyContinue)) { Escrever 'Baixe e instale o arquivo cloudflared-windows-amd64.msi, em https://developers.cloudflare.com/tunnel/downloads/, e abra este atalho de novo.'; exit 1 }
        if ((Read-Host '  Instalar agora? (S/N)') -notmatch '^\s*s') { Escrever 'Nada foi instalado.'; exit 1 }
        winget install --id Cloudflare.cloudflared --exact --source winget
        $programa = Achar-Cloudflared
        if (-not $programa) { Escrever 'A instalação não terminou. Veja a mensagem acima ou feche esta janela e abra o atalho de novo.' Red; exit 1 }
    }
    # A trava vale desde já: a porta só fica ocupada depois que o programa liga, e dois cliques seguidos abririam duas janelas.
    $vez = New-Object Threading.Mutex $false, "RedeSolidariaLink$Porta"
    if (-not $vez.WaitOne(0) -or (Get-NetTCPConnection -LocalPort $Porta -State Listen -ErrorAction SilentlyContinue)) {
        Escrever 'Já existe um link aberto em outra janela. Use aquele ou feche a outra janela antes.' Yellow; exit 1
    }

    # Fechar a janela no X não dá tempo de limpar: apaga o que sobrou das outras vezes.
    Remove-Item (Join-Path ([IO.Path]::GetTempPath()) 'rede-solidaria-link-*') -ErrorAction SilentlyContinue
    Escrever 'Este link mostra só a demonstração, com dados inventados. Não escreva dados de pessoas de verdade nela.'
    Escrever 'Quem tiver o link abre o site. O tráfego passa pela Cloudflare.'
    Write-Host ''
    Escrever 'Pedindo um link...'
    # Uma configuração só daqui, para não usar a de outro túnel que a pessoa já tenha neste computador.
    Set-Content $propria 'no-autoupdate: true' -Encoding ASCII
    $tunel = Start-Process $programa -NoNewWindow -PassThru -RedirectStandardError $log -ArgumentList 'tunnel', '--config', "`"$propria`"", '--no-autoupdate', '--url', "http://127.0.0.1:$Porta"
    $null = $tunel.Handle
    $limite = (Get-Date).AddMinutes(2); $link = $null
    while (-not ($link -and (Ler-Log) -match 'Registered tunnel connection')) {
        if ($tunel.HasExited -or (Get-Date) -gt $limite) {
            Escrever 'Não foi possível criar o link. Veja se há internet. Redes de escola e de empresa às vezes bloqueiam: tente pela internet do celular.' Red
            (Ler-Log) -split "`n" | Where-Object { $_ -match ' ERR |failed' } | Select-Object -Last 3 | ForEach-Object { Escrever $_.Trim() DarkGray }
            exit 1
        }
        Start-Sleep -Milliseconds 300
        $link = [regex]::Matches((Ler-Log), 'https://[a-z0-9-]+\.trycloudflare\.com') | ForEach-Object Value | Where-Object { $_ -ne 'https://api.trycloudflare.com' } | Select-Object -First 1
    }

    Escrever 'Ligando a demonstração... Na primeira vez pode levar vários minutos, porque ela baixa o que falta.'
    # Em pasta e modo próprios, para funcionar mesmo com "Abrir demonstracao" ligado em outra janela.
    $sistema = Start-Process dotnet -NoNewWindow -PassThru -WorkingDirectory ([Management.Automation.WildcardPattern]::Escape($raiz)) -ArgumentList 'run', '--project', 'api', '-c', 'Release', '--no-launch-profile', '--', 'demo', '--urls', "http://127.0.0.1:$Porta", '--PastaDados', '../dados/link-de-teste', '--LinkDeTeste', $link
    $null = $sistema.Handle
    $limite = (Get-Date).AddMinutes(20)
    while ($true) {
        if ($sistema.HasExited) { Escrever 'A demonstração não ligou. Veja a mensagem acima.' Red; exit 1 }
        if ((Get-Date) -gt $limite) { Escrever 'A demonstração demorou demais para ligar. Abra o atalho de novo: ele continua de onde parou.' Red; exit 1 }
        try { $null = Invoke-WebRequest -UseBasicParsing "http://127.0.0.1:$Porta/api/site" -TimeoutSec 5; break } catch { Start-Sleep -Milliseconds 500 }
    }

    # Na tomada, o computador não dorme sozinho enquanto o link está aberto. Fechar a tampa do notebook ainda derruba.
    try { (Add-Type -Name Energia -Namespace Rede -PassThru -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint e);')::SetThreadExecutionState([uint32]2147483649) | Out-Null } catch { }

    Escrever 'Esperando o link começar a funcionar. Pode levar alguns minutos: ainda não mande para ninguém.' Yellow
    $nome = ([Uri]$link).Host; $limite = (Get-Date).AddMinutes($EsperaMinutos); $inicio = Get-Date; $avisado = 0; $pronto = $false
    $donos = @(Resolve-DnsName trycloudflare.com -Type NS -DnsOnly -ErrorAction SilentlyContinue | Where-Object NameHost | ForEach-Object NameHost)
    while (-not $pronto -and (Get-Date) -lt $limite) {
        if ($tunel.HasExited -or $sistema.HasExited) { Escrever 'O link fechou antes da hora.' Red; exit 1 }
        $existe = Testar-Nome $nome $donos
        # Sem resposta das duas perguntas, resta experimentar o próprio link, depois de um tempo.
        if ($existe -or ($null -eq $existe -and ((Get-Date) - $inicio).TotalMinutes -ge 2)) { try { $pronto = (Invoke-WebRequest -UseBasicParsing "$link/api/site" -TimeoutSec 10).StatusCode -eq 200 } catch { } }
        if (-not $pronto) {
            $minutos = [int][Math]::Floor(((Get-Date) - $inicio).TotalMinutes)
            if ($minutos -gt $avisado) { $avisado = $minutos; Escrever "Ainda esperando ($minutos min)..." DarkGray }
            Start-Sleep 3
        }
    }

    Write-Host ''
    if ($pronto) { Escrever 'PRONTO! Pode mandar este link:' Green }
    else { Escrever 'O link ainda não respondeu daqui. Teste no celular, fora do Wi-Fi, antes de mandar:' Yellow }
    Write-Host ''
    Write-Host "      $link" -ForegroundColor White
    Write-Host ''
    if (-not $SoNaJanela) { try { Set-Clipboard $link; Escrever 'O link já foi copiado: é só colar na conversa.' } catch { } }
    Escrever 'Para testar a parte da equipe, mande também um dos acessos mostrados acima. As senhas mudam a cada vez.'
    Escrever 'Vai mandar para mais de uma pessoa? Entre como Coordenação e crie um acesso para cada uma em Ajustes. Quem divide o mesmo acesso derruba os outros ao sair.'
    Escrever 'O link vale enquanto esta janela estiver aberta. Para encerrar, feche a janela.'
    if ($pronto -and -not $SoNaJanela) { Start-Process $link }

    while (-not $tunel.HasExited -and -not $sistema.HasExited) { Start-Sleep 2 }
    Escrever 'O link foi encerrado.' Yellow
}
finally {
    foreach ($p in $tunel, $sistema) { if ($p -and -not $p.HasExited) { taskkill.exe /PID $p.Id /T /F *> $null } }
    Remove-Item $log, $propria -ErrorAction SilentlyContinue
}
