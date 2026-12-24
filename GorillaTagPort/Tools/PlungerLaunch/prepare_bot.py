"""Create the separately versioned adapter from the frozen cooperative baseline."""
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
s=(ROOT/'Assets/Port/PlungerCoop/PlungerCoop.txt').read_text(encoding='utf-8')
s=s.replace('2.0.0-coop-qa','2.1.0-bot-qa').replace('local game={','local companion=SoloCompanion.new("Plunger")\nlocal botTick\nlocal game={',1)
s=s.replace('PlungerCoopV2','PlungerBotV21')
s=s.replace('local function findPlayer(id)\n','local function findPlayer(id)\n    if companion:isBot(id) then return companion.actor end\n')
s=s.replace('local roster=net:players()','local roster=companion:participants(net:players())')
s=s.replace('    local text=a.."\\n"..b.."\\n"..c','    if companion.active then a="SOLO + BOT | STAGE "..game.stage end\n    local text=a.."\\n"..b.."\\n"..c')
s=s.replace('    local text=a.."\\n"..b.."\\n"..c','    if #net:players()==1 and not companion.active then a="SOLO + BOT OR TWO PLAYERS"; b="BOT JOINS AFTER 1.5 SECONDS"; c="ENTER THE MARKED START AREA" end\n    local text=a.."\\n"..b.."\\n"..c')
s=s.replace('BOTH SWIPE YOUR NUMBERED PANEL','SWIPE YOUR PANEL | BOT FOLLOWS').replace('BOTH ENTER THE GREEN START ZONE','ENTER THE MARKED START AREA')
needle='    if net.ready and net:isAuthority() then authorityTick(dt) end'
s=s.replace(needle,'''    if companion:sync(net:players(),dt,origin) and net:isAuthority() then
        net:newRound(); resetAttempt(game.started==1 and 1 or 0,0)
        game.id1=0; game.id2=0; pending=nil
        change("BOT_RECOVER","participation changed")
    end
    if net.ready and net:isAuthority() then botTick(dt); authorityTick(dt) end''')
bot=(ROOT/'Assets/Port/PlungerBot/BotAdapter.txt').read_text(encoding='utf-8')
s=s.replace('local function authorityTick(dt)',bot+'\nlocal function authorityTick(dt)')
(ROOT/'Assets/Port/PlungerBot/PlungerBot.txt').write_text(s,encoding='utf-8')
b=(ROOT/'Assets/Editor/PlungerCoop/PlungerCoopRelease.cs').read_text(encoding='utf-8')
b=b.replace('PlungerCoopRelease','PlungerBotRelease').replace('2.0.0-coop-qa','2.1.0-bot-qa')
b=b.replace('Port/PlungerCoop/PlungerCoop','Port/PlungerBot/PlungerBot')
b=b.replace('        PlungerCoopArt.Apply(content);','        PlungerCoopArt.Apply(content);\n        CompanionMarkers.Build(content);')
b=b.replace('        CompanionMarkers.Build(content);','''        CompanionMarkers.Build(content);
        GameObject.Find("EntryInstruction").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS";
        GameObject.Find("CoopEntrySummary").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS\\nENTER THE MARKED START AREA\\nFOLLOW YOUR ROLE AND BOT";
        GameObject.Find("PlungerStatus").GetComponent<TextMesh>().text="SOLO + BOT OR TWO PLAYERS\\nENTER THE MARKED START AREA\\nFOLLOW YOUR ROLE AND BOT";
        content.Find("PlungerLaunchArt/RecoveryTutorial/Instruction").GetComponent<TextMesh>().text=
            "SOLO: BOT JOINS AFTER 1.5 SECONDS\\nSWIPE YOUR PANEL TO RESUME\\nREAL PARTNER REPLACES BOT";
        GameObject.Find("GoalZoneInstruction").GetComponent<TextMesh>().text="TEAM EXIT\\nMEET YOUR HUMAN OR BOT PARTNER";
        foreach(var text in content.GetComponentsInChildren<TextMesh>(true))
            text.text=text.text.Replace("TWO PLAYERS TO CONTINUE","SOLO + BOT OR TWO PLAYERS")
                .Replace("WAITING FOR A PARTNER","SOLO + BOT OR TWO PLAYERS")
                .Replace("BOTH SWIPE YOUR OWN PANEL","SWIPE YOUR PANEL | BOT FOLLOWS");''')
b=b.replace('File.ReadAllText(Path.Combine(Application.dataPath,"Port/PlungerBot/PlungerBot.txt"))',
            'File.ReadAllText(Path.Combine(Application.dataPath,"Port/CompanionCommon.txt"))+"\\n"+\n            File.ReadAllText(Path.Combine(Application.dataPath,"Port/PlungerBot/PlungerBot.txt"))')
(ROOT/'Assets/Editor/PlungerBot/PlungerBotRelease.cs').write_text(b,encoding='utf-8')
p=(ROOT/'Tools/PlungerLaunch/build_coop.ps1').read_text(encoding='utf-8')
p=p.replace('PlungerCoopRelease','PlungerBotRelease').replace('Assets/Editor/PlungerCoop','Assets/Editor/PlungerBot').replace('Assets/Port/PlungerCoop/PlungerCoop','Assets/Port/PlungerBot/PlungerBot').replace("'Assets/Port/PlungerCoop'","'Assets/Port/PlungerBot'")
p=p.replace("$models =",'''Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/CompanionCommon.txt') -Destination (Join-Path $resolvedProject 'Assets/Port/CompanionCommon.txt')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/CompanionMarkers.cs')
$models =''')
p=p.replace('coop-sdk-','bot-sdk-')
(ROOT/'Tools/PlungerLaunch/build_bot.ps1').write_text(p,encoding='utf-8')
c=(ROOT/'Tools/PlungerLaunch/check_coop_release.py').read_text(encoding='utf-8')
c=c.replace('2.0.0-coop-qa','2.1.0-bot-qa').replace('Assets/Port/PlungerCoop/PlungerCoop','Assets/Port/PlungerBot/PlungerBot').replace('Assets/Editor/PlungerCoop/PlungerCoopRelease.cs','Assets/Editor/PlungerBot/PlungerBotRelease.cs').replace('coop-sdk-export.log','bot-sdk-export.log')
c=c.replace("+'\\n'+(ROOT/'Assets/Port/PlungerBot/PlungerBot.txt')","+'\\n'+(ROOT/'Assets/Port/CompanionCommon.txt').read_text(encoding='utf-8')+'\\n'+(ROOT/'Assets/Port/PlungerBot/PlungerBot.txt')")
c=c.replace("required.update('Anchor_'", "required.update({'PracticeCompanion','CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'})\n    required.update('Anchor_'")
c=c.replace("font_names={'PlungerStatus'","font_names={'CompanionStatus','PlungerStatus'")
c=c.replace("owned=['Assets/Port/MultiplayerCommon.txt'","owned=['Assets/Port/CompanionCommon.txt','Assets/Editor/CompanionMarkers.cs','Assets/Port/MultiplayerCommon.txt'")
c=c.replace("{'CoopHoldPad','CoopDock','CoopSocketCue','CoopPanel1','CoopPanel2'}","{'CompanionBody','CompanionLeftHand','CompanionRightHand','CoopHoldPad','CoopDock','CoopSocketCue','CoopPanel1','CoopPanel2'}")
c=c.replace('scales={};embedded=[]','scales={};embedded=[];characters={};renderers={}')
c=c.replace("fonts[owner]={'fileID'","characters[owner]=text.m_CharacterSize\n                    fonts[owner]={'fileID'")
c=c.replace("elif item.type.name=='Material':",'''elif item.type.name=='MeshRenderer':
                    renderer=item.read();owner=renderer.m_GameObject.read().m_Name
                    renderers[owner]={'enabled':bool(renderer.m_Enabled),'materials':[ref.read().m_Name for ref in renderer.m_Materials]}
                elif item.type.name=='Material':''')
c=c.replace("elif item.type.name=='BoxCollider':","elif item.type.name in ('BoxCollider','SphereCollider','CapsuleCollider','MeshCollider'):")
c=c.replace("combined='\\n'.join(texts)",'''combined='\\n'.join(texts)
            for phrase in ('SOLO + BOT OR TWO PLAYERS','ENTER THE MARKED START AREA','FOLLOW YOUR ROLE AND BOT','BOT JOINS AFTER 1.5 SECONDS','REAL PARTNER REPLACES BOT','SWAP'):
                assert phrase in combined,(platform,'missing bot tutorial',phrase)
            assert 'TWO PLAYERS TO CONTINUE' not in combined
            assert abs(characters['CompanionStatus']-.42)<.00001
            assert 'PracticeCompanionDepthFont' in renderers['CompanionStatus']['materials']
            for marker in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus'):
                assert marker in renderers and not renderers[marker]['enabled'],(platform,marker,'must start hidden')
                assert all(value>0 for value in scales[marker]),(platform,marker,'scale')''')
c=c.replace("'embedded_source_matches':embedded,'texts':texts}","'embedded_source_matches':embedded,'texts':texts,'companion_character_size':characters['CompanionStatus'],'companion_renderers':{n:renderers[n] for n in ('CompanionBody','CompanionLeftHand','CompanionRightHand','CompanionStatus')}}")
(ROOT/'Tools/PlungerLaunch/check_bot_release.py').write_text(c,encoding='utf-8')
