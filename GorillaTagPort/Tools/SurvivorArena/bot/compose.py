from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
VERSION="2.1.0-bot-qa"

def compose():
    folder=ROOT/"Assets/Port"
    return (folder/"HandHit.txt").read_text(encoding="utf-8-sig")+"\nbuild = \""+VERSION+"\"\n"+(folder/"MultiplayerCommon.txt").read_text(encoding="utf-8-sig")+"\n"+(folder/"CompanionCommon.txt").read_text(encoding="utf-8-sig")+"\n"+(folder/"SurvivorBot/SurvivorBotDriver.txt").read_text(encoding="utf-8-sig")+"\n"+(folder/"SurvivorBot/SurvivorBot.txt").read_text(encoding="utf-8-sig")

if __name__=="__main__":
    import sys
    Path(sys.argv[1]).write_text(compose(),encoding="utf-8")
