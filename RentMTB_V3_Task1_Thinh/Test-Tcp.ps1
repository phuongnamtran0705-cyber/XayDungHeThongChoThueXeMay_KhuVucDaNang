param([string]$ServerIp='127.0.0.1',[int]$Port=5000)
$ErrorActionPreference='Stop'
function Open-Client {
    $c=New-Object System.Net.Sockets.TcpClient
    try {
        $t=$c.ConnectAsync($ServerIp,$Port)
        if(-not $t.Wait(5000)){throw 'Connect timeout'}
        $c.ReceiveTimeout=5000; $c.SendTimeout=5000
        return $c
    } catch {$c.Dispose(); throw}
}
function Send-Frame($s,[string]$json){
    $b=[Text.Encoding]::UTF8.GetBytes($json)
    $h=[BitConverter]::GetBytes([Net.IPAddress]::HostToNetworkOrder([int]$b.Length))
    $s.Write($h,0,4); $s.Write($b,0,$b.Length)
}
function Read-Bytes($s,[int]$n){
    $b=New-Object byte[] $n; $pos=0
    while($pos -lt $n){$r=$s.Read($b,$pos,$n-$pos);if($r -eq 0){throw 'Connection closed'};$pos+=$r}
    return ,$b
}
function Read-Frame($s){
    $h=Read-Bytes $s 4
    $n=[Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($h,0))
    if($n -le 0 -or $n -gt 4194304){throw 'Invalid response length'}
    $b=Read-Bytes $s $n
    return ([Text.Encoding]::UTF8.GetString($b)|ConvertFrom-Json)
}
function Ping-Client($c,[string]$id){
    $s=$c.GetStream(); Send-Frame $s ('{"requestId":"'+$id+'","action":"PING","data":null}')
    $r=Read-Frame $s
    if($r.requestId -ne $id -or $r.success -ne $true -or $r.message -ne 'PONG'){throw "PING failed: $id"}
}
$clients=@()
try {
    for($i=0;$i -lt 4;$i++){$clients+=Open-Client}
    for($i=0;$i -lt 4;$i++){Send-Frame ($clients[$i].GetStream()) ('{"requestId":"ping'+$i+'","action":"PING","data":null}')}
    for($i=0;$i -lt 4;$i++){
        $r=Read-Frame ($clients[$i].GetStream()); if($r.requestId -ne "ping$i" -or $r.success -ne $true -or $r.message -ne 'PONG'){throw "Client $i failed"}
    }
    Write-Host 'PASS: 4 TCP clients / 4 JSON responses' -ForegroundColor Green
    $s=$clients[0].GetStream();Send-Frame $s '{"requestId":"bad1","action":"","data":null}'
    $r=Read-Frame $s
    if($r.requestId -ne 'bad1' -or $r.success -ne $false -or $r.message -ne 'INVALID_REQUEST'){throw 'Invalid envelope not rejected correctly'}
    Ping-Client $clients[0] 'afterbad'
    Write-Host 'PASS: invalid envelope rejected; connection still usable' -ForegroundColor Green
    Send-Frame ($clients[1].GetStream()) '{invalid json'
    try { $v=$clients[1].GetStream().ReadByte(); if($v -ne -1){throw 'Unexpected response to malformed JSON'} }
    catch [System.IO.IOException] { if($_.Exception.InnerException -is [System.Net.Sockets.SocketException] -and $_.Exception.InnerException.SocketErrorCode -eq [System.Net.Sockets.SocketError]::ConnectionReset){} else{throw} }
    Ping-Client $clients[2] 'afterbroken'
    Write-Host 'PASS: malformed JSON closes only offending client' -ForegroundColor Green
    Write-Host 'ALL TCP SMOKE TESTS PASSED' -ForegroundColor Green
} finally {foreach($c in $clients){$c.Dispose()}}
