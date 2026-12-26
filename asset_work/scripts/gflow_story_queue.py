"""Story illustrations (memories, opening, ending) with gflow-cli; one job at a time.

  python3 asset_work/scripts/gflow_story_queue.py [scene ...]     # no scene = every scene without an output yet
  python3 asset_work/scripts/gflow_story_queue.py pick            # crop the picks into output/UI/Story/STORY_*.png

Raw pictures land in asset_work/ui_src/raw/story_<scene>/; PICK says which one the game uses.
"""
import glob
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RAW = os.path.join(ROOT, "asset_work", "ui_src", "raw")
OUT = os.path.join(ROOT, "asset_work", "output", "UI", "Story")
GFLOW = os.environ.get("GFLOW", os.path.expanduser("~/github-repos/gflow-cli/.venv/bin/gflow"))

STYLE = ("Painterly chibi anime storybook illustration for a cute fantasy mobile game, soft warm light, dreamy hazy edges like a "
         "memory, rich colours, clean shapes, cinematic portrait composition with calm empty space in the lower third. No text, no "
         "letters, no watermark, the picture fills the whole frame edge to edge without any painted or torn border. ")
WITCH = ("a little chibi anime witch girl with a big head, honey-blonde bob hair fading to pink tips, large violet eyes, an oversized "
         "floppy purple witch hat with a gold rim and a tiny dumpling pin, a lilac bell-sleeved robe with a violet capelet, a cream "
         "ruffled skirt and brown boots")
BAO = ("Bao, a small living steamed dumpling creature the size of a melon, perfectly round with a pleated twisted top, no ears, no tail, tiny stubby paws, soft pearly pastel-rainbow skin, big "
       "sparkling dark eyes, rosy cheeks and a small gold star on its forehead")
KING = "a round kind old king with a white beard, a golden crown and a red royal cape"

SCENES = {
    "opening": f"{WITCH} lies asleep in a sunny forest clearing among red mushrooms, her huge hat over half her face, tiny glowing purple motes drift up from the hat, a stone tower disappears into the clouds far behind.",
    "memory1": f"In a cosy candle-lit attic {WITCH.replace('an oversized floppy purple witch hat with a gold rim and a tiny dumpling pin, ', '')} sews a gold rim onto an enormous purple hat on her lap, smiling proudly, stars outside the round window.",
    "memory2": f"{KING} sits alone at the end of a very long empty banquet table with dozens of empty chairs, one candle, blue moonlight through tall palace windows, melancholic.",
    "memory3": f"{WITCH} raises her staff and lights a gigantic warm bonfire in a snowy mountain village at night, freezing villagers wrapped in blankets gather round and smile, she herself looks lost and puzzled.",
    "memory4": f"In a palace kitchen workshop {WITCH} kneads a ball of glowing star-dusted dough on a floury table, a golden star floats above it, magic circles, bamboo steamers, hopeful mood.",
    "memory5": f"A bamboo steamer opens in golden steam and {BAO} looks up for the very first time at {WITCH}, who holds her hands to her cheeks with happy tears, tender mood.",
    "memory6": f"High in a dark tower room at night a spell bursts: glowing purple crystal shards fly out of the hat of {WITCH}, who staggers back, while {BAO} reaches for her in fright, dramatic violet light.",
    "memory7": f"{BAO} peeks through a slightly open golden palace door into a bright banquet hall, where startled noble guests jump up from their chairs and back away, the little dumpling looks hurt, sad mood.",
    "memory8": f"On a windy tower balcony in a thunderstorm {BAO}, alone, holds up a small lantern and looks for someone far below, behind it several unfinished round dumpling creatures of different colours glow softly, longing mood.",
    "memory9": f"{WITCH} walks down an endless spiral stair inside a crystal tower, seen from behind, her head bowed, glowing memory shards falling from her hat and shattering on the steps behind her, lonely mood.",
    "sorry": f"In a ruined golden throne room {WITCH} kneels and hugs {BAO} tightly, both with tears and small smiles, warm morning light breaks through the window, pastel sparkles, deeply touching.",
    "feast": f"A joyful night banquet on a palace terrace under lanterns: {BAO} sits in the middle of a long table full of steaming dumplings beside {WITCH} and {KING}, surrounded by many cheerful villagers in colourful clothes, fireworks, everybody laughing.",
}
PICK = {"opening": 1, "memory4": 1, "memory5": 1, "memory8": 1, "memory9": 1, "sorry": 1, "feast": 1}


def generate(scene):
    out = os.path.join(RAW, "story_" + scene)
    os.makedirs(out, exist_ok=True)
    print("SCENE", scene, flush=True)
    result = subprocess.run(["xvfb-run", "-a", GFLOW, "image", "t2i", STYLE + SCENES[scene], "--model", "nano2", "--aspect", "9:16", "-n", "2", "--out", out, "--json"], capture_output=True, text=True, timeout=600)
    print(result.returncode, (result.stdout or result.stderr)[-300:], flush=True)


def pick():
    from PIL import Image

    os.makedirs(OUT, exist_ok=True)
    for scene in SCENES:
        files = sorted(f for f in glob.glob(os.path.join(RAW, "story_" + scene, "*")) if f.lower().endswith((".jpg", ".png", ".jpeg")))
        image = Image.open(files[PICK.get(scene, 0)]).convert("RGB")
        width, height = image.size
        side = min(width, int(height * 9 / 16))
        image = image.crop(((width - side) // 2, 0, (width + side) // 2, height)).resize((720, 1280), Image.LANCZOS)
        image.save(os.path.join(OUT, f"STORY_{scene.capitalize()}.png"))
    print("STORY_PICK_OK")


if __name__ == "__main__":
    if sys.argv[1:] == ["pick"]:
        pick()
    else:
        for name in sys.argv[1:] or [s for s in SCENES if not glob.glob(os.path.join(RAW, "story_" + s, "*"))]:
            generate(name)
