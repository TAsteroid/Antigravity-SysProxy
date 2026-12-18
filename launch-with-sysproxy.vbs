Option Explicit

Const DEDICATED_PROXY = ""
Const SYNC_VSCODE_SETTINGS = True

Dim sh, fso, env, proxyEnable, proxyServer, httpProxy, httpsProxy, socksProxy
Dim parts, part, eqPos, k, v, exePath, cmd, i, arg, dedicatedHostPort, hasProxyFlag

Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
Set env = sh.Environment("PROCESS")

Function StripScheme(rawVal)
    Dim s
    s = Trim(CStr(rawVal))
    If LCase(Left(s, 7)) = "http://" Then s = Mid(s, 8)
    If LCase(Left(s, 8)) = "https://" Then s = Mid(s, 9)
    If LCase(Left(s, 9)) = "socks5://" Then s = Mid(s, 10)
    If LCase(Left(s, 8)) = "socks://" Then s = Mid(s, 9)
    StripScheme = s
End Function

httpProxy = ""
httpsProxy = ""
socksProxy = ""
dedicatedHostPort = StripScheme(DEDICATED_PROXY)

If Len(dedicatedHostPort) > 0 Then
    httpProxy = dedicatedHostPort
    httpsProxy = dedicatedHostPort
    socksProxy = dedicatedHostPort
Else
    proxyEnable = 0
    proxyServer = ""

    On Error Resume Next
    proxyEnable = sh.RegRead("HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings\ProxyEnable")
    proxyServer = Trim(CStr(sh.RegRead("HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings\ProxyServer")))
    On Error GoTo 0

    If proxyEnable = 1 And Len(proxyServer) > 0 Then
        If InStr(proxyServer, "=") > 0 Then
            parts = Split(proxyServer, ";")
            For Each part In parts
                eqPos = InStr(part, "=")
                If eqPos > 0 Then
                    k = LCase(Trim(Left(part, eqPos - 1)))
                    v = Trim(Mid(part, eqPos + 1))
                    If k = "http" Then httpProxy = v
                    If k = "https" Then httpsProxy = v
                    If k = "socks" Or k = "socks5" Then socksProxy = v
                End If
            Next
            If httpProxy = "" And httpsProxy <> "" Then httpProxy = httpsProxy
            If httpsProxy = "" And httpProxy <> "" Then httpsProxy = httpProxy
            If socksProxy = "" Then socksProxy = httpProxy
        Else
            httpProxy = proxyServer
            httpsProxy = proxyServer
            socksProxy = proxyServer
        End If

        httpProxy = StripScheme(httpProxy)
        httpsProxy = StripScheme(httpsProxy)
        socksProxy = StripScheme(socksProxy)
    End If
End If

If Len(httpProxy) > 0 Then
    env("HTTP_PROXY") = "http://" & httpProxy
    env("http_proxy") = "http://" & httpProxy
    env("HTTPS_PROXY") = "http://" & httpsProxy
    env("https_proxy") = "http://" & httpsProxy
    env("ALL_PROXY") = "socks5://" & socksProxy
    env("NO_PROXY") = "localhost,127.0.0.1,::1"
    env("no_proxy") = "localhost,127.0.0.1,::1"
Else
    On Error Resume Next
    env.Remove("HTTP_PROXY")
    env.Remove("http_proxy")
    env.Remove("HTTPS_PROXY")
    env.Remove("https_proxy")
    env.Remove("ALL_PROXY")
    On Error GoTo 0
End If

Function SetJsonKey(jsonText, keyName, rawValue)
    Dim re, escapedKey, openBrace, prefix, suffix, nl
    escapedKey = Replace(keyName, ".", "\.")
    Set re = New RegExp
    re.Pattern = "(^|[\r\n][ \t]*|[{,][ \t]*)([""']" & escapedKey & "[""'][ \t]*:[ \t]*)(""(?:[^""\\]|\\.)*""|true|false|null|-?\d+(?:\.\d+)?)"
    re.Global = False
    re.IgnoreCase = False
    re.Multiline = True

    If re.Test(jsonText) Then
        SetJsonKey = re.Replace(jsonText, "$1$2" & rawValue)
        Exit Function
    End If

    openBrace = InStr(jsonText, "{")
    If openBrace <= 0 Then
        SetJsonKey = jsonText
        Exit Function
    End If

    prefix = Left(jsonText, openBrace)
    suffix = Mid(jsonText, openBrace + 1)

    If InStr(jsonText, vbCrLf) > 0 Then
        nl = vbCrLf
    Else
        nl = vbLf
    End If

    SetJsonKey = prefix & nl & "  """ & keyName & """: " & rawValue & "," & suffix
End Function

Sub UpdateSettingsJson(filePath, proxyUrl)
    On Error Resume Next
    Dim folderPath, stm, content, newContent, trimmed
    folderPath = fso.GetParentFolderName(filePath)
    If Not fso.FolderExists(folderPath) Then Exit Sub

    content = ""
    If fso.FileExists(filePath) Then
        Set stm = CreateObject("ADODB.Stream")
        stm.Type = 2
        stm.Charset = "utf-8"
        stm.Open
        stm.LoadFromFile filePath
        content = stm.ReadText(-1)
        stm.Close
        If Err.Number <> 0 Then
            Err.Clear
            Exit Sub
        End If
    End If

    If Len(content) > 0 Then
        If AscW(Left(content, 1)) = &HFEFF Then
            content = Mid(content, 2)
        End If
    End If

    trimmed = Trim(Replace(Replace(Replace(content, vbCr, ""), vbLf, ""), vbTab, ""))

    If Len(trimmed) = 0 Or trimmed = "{}" Then
        If Len(proxyUrl) > 0 Then
            newContent = "{" & vbCrLf & _
                "  ""http.proxy"": """ & proxyUrl & """," & vbCrLf & _
                "  ""http.proxySupport"": ""override""," & vbCrLf & _
                "  ""http.proxyStrictSSL"": false" & vbCrLf & _
                "}" & vbCrLf
        Else
            newContent = "{" & vbCrLf & _
                "  ""http.proxy"": """"," & vbCrLf & _
                "  ""http.proxySupport"": ""on""" & vbCrLf & _
                "}" & vbCrLf
        End If
    Else
        newContent = content
        If Len(proxyUrl) > 0 Then
            newContent = SetJsonKey(newContent, "http.proxy", """" & proxyUrl & """")
            newContent = SetJsonKey(newContent, "http.proxySupport", """override""")
            newContent = SetJsonKey(newContent, "http.proxyStrictSSL", "false")
        Else
            newContent = SetJsonKey(newContent, "http.proxy", """""")
            newContent = SetJsonKey(newContent, "http.proxySupport", """on""")
        End If
    End If

    If Len(newContent) > 0 Then
        Dim utf8Stm, binStm, hdr
        Set utf8Stm = CreateObject("ADODB.Stream")
        utf8Stm.Type = 2
        utf8Stm.Charset = "utf-8"
        utf8Stm.Open
        utf8Stm.WriteText newContent
        utf8Stm.Position = 0
        utf8Stm.Type = 1
        If utf8Stm.Size >= 3 Then
            hdr = utf8Stm.Read(3)
            If Not (AscB(MidB(hdr, 1, 1)) = &HEF And AscB(MidB(hdr, 2, 1)) = &HBB And AscB(MidB(hdr, 3, 1)) = &HBF) Then
                utf8Stm.Position = 0
            End If
        End If
        Set binStm = CreateObject("ADODB.Stream")
        binStm.Type = 1
        binStm.Open
        If utf8Stm.Position < utf8Stm.Size Then
            binStm.Write utf8Stm.Read(-1)
        End If
        binStm.SaveToFile filePath, 2
        binStm.Close
        utf8Stm.Close
    End If
    On Error GoTo 0
End Sub

Dim appData, proxyUrlForJson
If SYNC_VSCODE_SETTINGS Then
    appData = sh.ExpandEnvironmentStrings("%APPDATA%")
    If Len(httpProxy) > 0 Then
        proxyUrlForJson = "http://" & httpProxy
    Else
        proxyUrlForJson = ""
    End If
    UpdateSettingsJson appData & "\Antigravity\User\settings.json", proxyUrlForJson
    UpdateSettingsJson appData & "\Antigravity IDE\User\settings.json", proxyUrlForJson
End If

Function FormatCmdArg(rawArg)
    Dim s, reQuote, reTrail
    s = CStr(rawArg)
    If Len(s) = 0 Or InStr(s, " ") > 0 Or InStr(s, vbTab) > 0 Or InStr(s, """") > 0 Then
        Set reQuote = New RegExp
        reQuote.Pattern = "(\\*)" & """"
        reQuote.Global = True
        s = reQuote.Replace(s, "$1$1\""")

        Set reTrail = New RegExp
        reTrail.Pattern = "(\\*)$"
        reTrail.Global = False
        s = reTrail.Replace(s, "$1$1")

        FormatCmdArg = """" & s & """"
    Else
        FormatCmdArg = s
    End If
End Function

exePath = sh.ExpandEnvironmentStrings("%LOCALAPPDATA%\Programs\antigravity\Antigravity.exe")
cmd = """" & exePath & """"
hasProxyFlag = False
For i = 0 To WScript.Arguments.Count - 1
    arg = WScript.Arguments(i)
    If LCase(Left(arg, 14)) = "--proxy-server" Then hasProxyFlag = True
    cmd = cmd & " " & FormatCmdArg(arg)
Next

If Len(dedicatedHostPort) > 0 And Not hasProxyFlag Then
    cmd = cmd & " --proxy-server=""http://" & httpProxy & """ --proxy-bypass-list=""localhost;127.0.0.1;::1"""
End If

sh.CurrentDirectory = fso.GetParentFolderName(exePath)
sh.Run cmd, 1, False
