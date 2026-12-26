. ./_chk/ui.ps1
$p=Start-App (gi Calculator/bin/Release/*/Calculator.exe).FullName; $w=Win $p; Shot start
function B($t){ foreach($k in $t){ Press (Find $w $k 'id') } }
function D(){ Val (Find $w 'txtBx_Result' 'id') }
B @('btn_clear','btn_1','btn_dot','btn_5','btn_ad','btn_2','btn_equal'); Check ((D) -eq '3.5') "1.5+2 -> $(D)"
B @('btn_clear','btn_8','btn_div','btn_0','btn_equal'); Check ((D) -like 'Cannot*') "8/0 -> $(D)"; Shot div0
B @('btn_clear'); [M]::SetForegroundWindow($p.MainWindowHandle)|Out-Null; Keys '8/2.5{ENTER}'; Check ((D) -eq '3.2') "keyboard -> $(D)"; Shot end
Check (!$p.HasExited) 'still running'; Done
