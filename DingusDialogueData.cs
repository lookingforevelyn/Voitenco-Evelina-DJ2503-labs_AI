using System.Collections.Generic;
using UnityEngine;

public enum DingusMood
{
    Calm,
    Worried,
    Encouraging,
    Proud,
    Lonely,
    Playful
}

public enum OxygenDisciplineMode
{
    Normal,
    Strict,
    Relaxed
}

[System.Serializable]
public class DialogueLine
{
    public string id;
    [TextArea(2, 4)]
    public string text;
    [Tooltip("How many seconds the line stays on screen (default 15)")]
    public float duration = 15f;
    [Tooltip("If true — the line plays only once per playthrough")]
    public bool playOnce = true;

    [HideInInspector]
    public bool hasPlayed = false;

    public DialogueLine(string id, string text, bool playOnce = true, float duration = 15f)
    {
        this.id = id;
        this.text = text;
        this.playOnce = playOnce;
        this.duration = duration;
    }
}

public class QueuedDialogue
{
    public string id;
    public string text;
    public Sprite portrait;
    public float duration;
    public bool isAmbientMonologue;
    public bool isPriority;
    public System.Action onComplete;
}

[System.Serializable]
public class DingusDialogueDatabase
{
    [Header("Block A: Intro & First Contact")]
    public DialogueLine A1 = new DialogueLine("A1", "Systems online... Human detected! Hi! I'm Dingus, the station assistant. If you can hear me, take a couple of steps.");
    public DialogueLine A2 = new DialogueLine("A2", "Great, you're moving! Your rocket crashed, but you're in one piece, and that's what matters. Come on, I'll show you where you can rest.");
    public DialogueLine A3 = new DialogueLine("A3", "Gravity here is six times weaker than on Earth, so your steps are pretty long. Don't jump too high, or I'll have to catch you mid-air. Though I don't actually know how to catch.");
    public DialogueLine A4 = new DialogueLine("A4", "Hey, don't fall asleep on me! The dome is just a little further.");
    public DialogueLine A5 = new DialogueLine("A5", "This station has been empty for three years. They left me on duty here, and you're the first visitor all this time. Come on in, don't be shy!");
    public DialogueLine A6 = new DialogueLine("A6", "Welcome to the base! We've got air, light, and even plants. Though they get offended when people forget about them.");

    [Header("Block B: Base Tutorial (Dome 1)")]
    public DialogueLine B1 = new DialogueLine("B1", "This is our base. It's safe here: your oxygen won't drain, so feel free to look around.");
    public DialogueLine B2 = new DialogueLine("B2", "The purchase terminal. We use coins to buy upgrades. Just don't sell everything you find: the rocket needs some of those materials.");
    public DialogueLine B3 = new DialogueLine("B3", "The plants produce oxygen. If you stand near them, your tank refills faster. Also, they like it when you talk to them. I've tested it.");
    public DialogueLine B5 = new DialogueLine("B5", "There's one problem. This rocket takes two to launch: one pilots, the other monitors the systems. You can't lift it off alone. We need a partner.");
    public DialogueLine B6 = new DialogueLine("B6", "Don't worry! I don't know where to find one yet, but I'll keep listening to the comms. For now, let's focus on gathering materials.");

    [Header("Block C: Dome 2 & Exploration")]
    public DialogueLine C1 = new DialogueLine("C1", "See those? Resource deposits. Hold down the left mouse button and dig.");
    public DialogueLine C2 = new DialogueLine("C2", "Off to a good start! Lunar rock is tough, so be patient.");
    public DialogueLine C3 = new DialogueLine("C3", "That's magnetite: a lunar crystal, fine-grained stone. It's sharp and clingy, like tiny shards of glass. That's why your spacesuit is so thick.");
    public DialogueLine C4 = new DialogueLine("C4", "Verdelite! We need it for the rocket's frame. Logged it in the journal.");
    public DialogueLine C5 = new DialogueLine("C5", "Here's your rocket. Doesn't look great, but it can be repaired. We need eight different materials. I've already made a checklist.");
    public DialogueLine C6 = new DialogueLine("C6", "Half oxygen left. Don't forget about the trip back.", false);
    public DialogueLine C7 = new DialogueLine("C7", "Oxygen is running low! Hurry back to the Domes!", false);
    public DialogueLine C8 = new DialogueLine("C8", "Phew! I triggered an emergency recall. Take a breather.", false);
    public DialogueLine C9 = new DialogueLine("C9", "Found nothing? It happens. Try digging deeper or turn left—the glow is stronger over there.", false);

    [Header("Block D: Selling & Upgrades")]
    public DialogueLine D1 = new DialogueLine("D1", "Your first coins! Now you can buy an upgrade. Try the shovel—you'll dig much faster.");
    public DialogueLine D2 = new DialogueLine("D2", "Hold on! We need that material for the rocket. Better set it aside for the checklist.", false);
    public DialogueLine D3 = new DialogueLine("D3", "Not enough coins yet. Dig up a bit more, I'll wait.", false);
    public DialogueLine D4 = new DialogueLine("D4", "Feel the difference? Your tool got better, and you look more confident too.", false);
    public DialogueLine D5 = new DialogueLine("D5", "More oxygen means more time to explore. Just don't get careless—you still need to watch that gauge.", false);
    public DialogueLine D6 = new DialogueLine("D6", "Your shovel is sturdy enough to break through to the second layer. You'll find aluminum, ice, and silicon down there.");
    public DialogueLine D7 = new DialogueLine("D7", "The third layer is open. That's where the most valuable stuff hides.");

    [Header("Block E: Material Discoveries")]
    public DialogueLine E1 = new DialogueLine("E1", "Verdelite! Light and durable. Just what we need for the rocket hull.");
    public DialogueLine E2 = new DialogueLine("E2", "Ice! We can extract water and fuel from it. On the Moon, it hides in the darkest spots.");
    public DialogueLine E3 = new DialogueLine("E3", "Citrine is needed for the electronics. Without it, the rocket won't even start.");
    public DialogueLine E4 = new DialogueLine("E4", "Fluorite. What a rare find! That'll be enough for the engine frame.");
    public DialogueLine E5 = new DialogueLine("E5", "Crystallite! That's the fuel of the future. Guard it like the apple of your eye. If I had eyes.");
    public DialogueLine E6 = new DialogueLine("E6", "No way... A Rainbow Crystal! Those are one in a million. That's the heart of the engine.");
    public DialogueLine E7 = new DialogueLine("E7", "Another one of those? You can sell the spare.", false);
    public DialogueLine E8 = new DialogueLine("E8", "Half the materials found! We're halfway there.");
    public DialogueLine E9 = new DialogueLine("E9", "Just one material left. I can already hear the engine humming. Actually, that might just be the ventilation.");

    [Header("Block G: Approaching Dingus (Radius)")]
    public DialogueLine G1 = new DialogueLine("G1", "Oh, you're back! How's the digging going?");
    public DialogueLine G2 = new DialogueLine("G2", "Look at all those coins! Maybe it's time to upgrade your gear?", false);
    public DialogueLine G3 = new DialogueLine("G3", "Don't sweat it, the coins will come. Just keep digging.", false);
    public DialogueLine G4 = new DialogueLine("G4", "I heard you found something special!", false);
    public DialogueLine G5 = new DialogueLine("G5", "Oops! Did you hear me talking to myself? I was just running diagnostics on my voice modules.", false);
    public DialogueLine G6 = new DialogueLine("G6", "You almost ran out of air! Let's make a deal: head back at 20 percent, not 5.", false);

    [Header("Block H: Talk on E Key (Every 10 Min)")]
    public List<DialogueLine> H_Pool = new List<DialogueLine>
    {
        new DialogueLine("H1", "Gravity on the Moon is six times weaker than on Earth. You weigh as much as a kitten here. And me... well, I weigh less than a kitten.", false),
        new DialogueLine("H2", "The Moon is drifting away from Earth by about 3.8 centimeters a year. Just a tiny bit, but it's slowly leaving.", false),
        new DialogueLine("H3", "A single day on the Moon lasts almost a month: about two weeks of daylight and two weeks of darkness. Good thing the dome has lamps.", false),
        new DialogueLine("H4", "From this side of the Moon, Earth always hangs in the exact same spot in the sky. Quite a view.", false),
        new DialogueLine("H5", "There's no wind here, so astronaut footprints last for a very, very long time. Maybe tracks from the first expeditions are still out there.", false),
        new DialogueLine("H6", "There's no air here, which means no sound. You only hear your shovel clanking because the vibrations travel through your spacesuit.", false),
        new DialogueLine("H7", "The Moon gets moonquakes. They last longer than earthquakes and echo deep through the rock.", false),
        new DialogueLine("H8", "Water ice hides inside permanently shadowed craters on the Moon. It's super valuable for future bases.", false),
        new DialogueLine("H9", "I'm doing great! Well, as great as a cat who spent three years chatting with plants can be.", false),
        new DialogueLine("H10", "My processor froze yesterday. For five minutes I thought I was a toaster. It passed eventually.", false),
        new DialogueLine("H11", "Ever since you showed up, my battery seems to charge faster. Not a scientific fact, just a feeling.", false),
        new DialogueLine("H12", "Tell me, what did you see down in the mine? I can only see what your helmet camera picks up.", false)
    };

    [Header("Block I: Dingus Ambient Monologues")]
    public DialogueLine I1 = new DialogueLine("I1", "Let's see... checking the pumps. Pumps are fine. Lights are fine. Ventilation... is pretending to be fine.", false);
    public DialogueLine I2 = new DialogueLine("I2", "Three years. That's one thousand ninety-five days. I counted. Well, I counted until I lost track around nine hundred.", false);
    public DialogueLine I3 = new DialogueLine("I3", "How are you doing today, little flower? Not answering? Thought so. That's okay, you're just thinking.", false);
    public DialogueLine I4 = new DialogueLine("I4", "Dust on the camera again. I wipe and wipe... and it keeps coming back. Lunar dust is stubborn stuff.", false);
    public DialogueLine I6 = new DialogueLine("I6", "Six researchers used to live here. One of them played the guitar. Not very well, but I liked it.", false);
    public DialogueLine I8 = new DialogueLine("I8", "I hear the clank of digging. Nice sound. Means the station is alive again.", false);
    public DialogueLine I9 = new DialogueLine("I9", "I hope they remember to watch their oxygen. I'm not worried. It's just an elevated processor clock speed.", false);
    public DialogueLine I10 = new DialogueLine("I10", "I want to dig like that too. Even though I don't have hands. Okay, I want hands.", false);
    public DialogueLine I11 = new DialogueLine("I11", "I wonder what it's like back home? Probably raining. Or snowing. Or both. I've never seen rain.", false);
    public DialogueLine I12 = new DialogueLine("I12", "It got quieter when you went out to dig. I'm not lonely. I'm just listening very carefully to the silence.", false);

    [Header("Block K: Oxygen Discipline")]
    public DialogueLine K1 = new DialogueLine("K1", "Sixty percent. Let's start thinking about heading back.", false);
    public DialogueLine K2 = new DialogueLine("K2", "Forty percent. High time to wrap things up and head back.", false);
    public DialogueLine K3 = new DialogueLine("K3", "Twenty-five! No, seriously, it's time to go.", false);
    public DialogueLine K4 = new DialogueLine("K4", "Fifteen percent! Run back to the dome.", false);
    public DialogueLine K5 = new DialogueLine("K5", "Let's make a deal: I'm going to warn you earlier from now on. No offense. I just get nervous.", false);
    public DialogueLine K6 = new DialogueLine("K6", "Three trips back with plenty to spare. I won't nag you as often anymore. I trust you.", false);
    public DialogueLine K7 = new DialogueLine("K7", "Twenty percent. You know the drill.", false);
    public DialogueLine K8 = new DialogueLine("K8", "Back with plenty to spare! Tank's nearly full. Now that's what I call planning.", false);
    public DialogueLine K9 = new DialogueLine("K9", "Made it back just in time. Maybe five minutes to spare, tops. Still counts.", false);
    public DialogueLine K10 = new DialogueLine("K10", "Nine percent... I had enough time to calculate every way that could've gone wrong. Let's not do that again.", false);
    public DialogueLine K11 = new DialogueLine("K11", "Happens to the best of us. Next time, though, I'm starting my warnings a lot earlier.");
    public DialogueLine K12 = new DialogueLine("K12", "Twice in a row! I'm not yelling. I'm just beeping very loudly.", false);
    public DialogueLine K13 = new DialogueLine("K13", "Maybe it's time to buy a bigger oxygen tank? You've got the coins. You'll feel safer. And so will I.", false);
    public DialogueLine K14 = new DialogueLine("K14", "Three trips without a single panic. You're officially the calmest prospector on the station. The only one, sure, but still.", false);
    public DialogueLine K15 = new DialogueLine("K15", "Two solid returns in a row. Switching back to normal warnings. Good job.", false);

    [Header("Block N: Dingus Mood States")]
    public DialogueLine NC1 = new DialogueLine("NC1", "All quiet. The station is humming smoothly.", false);
    public DialogueLine NC2 = new DialogueLine("NC2", "A good day for digging. Though on the Moon it's always either day or night, and nobody asks.", false);
    public DialogueLine NC3 = new DialogueLine("NC3", "Shovel, oxygen, station. Good team.", false);

    public DialogueLine NW1 = new DialogueLine("NW1", "I don't like how low that oxygen level is getting. Let's head back, okay?", false);
    public DialogueLine NW2 = new DialogueLine("NW2", "I'm watching the gauge. Stay focused, I've got eyes on it.", false);
    public DialogueLine NW3 = new DialogueLine("NW3", "Head toward the dome, I'm right here.", false);
    public DialogueLine NW4 = new DialogueLine("NW4", "Phew. Breathe in, breathe out. Everyone's breathing. Well, you're breathing.", false);

    public DialogueLine NU1 = new DialogueLine("NU1", "It's okay, just a bit of bad luck. The rare stuff always hides longer.", false);
    public DialogueLine NU2 = new DialogueLine("NU2", "You're stubborn. I noticed that. It's a good thing.", false);
    public DialogueLine NU3 = new DialogueLine("NU3", "Step by step. You've got a shovel in your hands—we'll find the rest.", false);
    public DialogueLine NU4 = new DialogueLine("NU4", "See? Everything worked out. I never doubted you. Mostly.", false);

    public DialogueLine NP1 = new DialogueLine("NP1", "You did great!", false);
    public DialogueLine NP2 = new DialogueLine("NP2", "A good day for the station. I'd do a little dance, but I'm feeling lazy.", false);
    public DialogueLine NP3 = new DialogueLine("NP3", "If I had a notebook, I'd draw you a gold star.", false);

    public DialogueLine NL1 = new DialogueLine("NL1", "You're back! It was quiet in here. I counted the lamps. There are twelve.", false);
    public DialogueLine NL2 = new DialogueLine("NL2", "You were gone. I wasn't lonely. I was just double-checking the systems. Three times.", false);
    public DialogueLine NL3 = new DialogueLine("NL3", "Tell me something. Anything at all. Even about rocks.", false);
    public DialogueLine NL4 = new DialogueLine("NL4", "You know, the station sounds better with you around.", false);

    public DialogueLine NF1_Part1 = new DialogueLine("NF1_1", "Riddle time: if a rock falls on the Moon, does it land quieter or louder than on Earth? Think about it.", false, 10f);
    public DialogueLine NF1_Part2 = new DialogueLine("NF1_2", "Correct answer: there won't be any sound at all!", false, 15f);
    public DialogueLine NF2_Part1 = new DialogueLine("NF2_1", "Let's have a contest: whoever finds citrine first wins.", false, 10f);
    public DialogueLine NF2_Part2 = new DialogueLine("NF2_2", "I'm going to lose—I don't know how to dig.", false, 15f);
    public DialogueLine NF3 = new DialogueLine("NF3", "Heard the joke about lunar dust? No? Me neither, I haven't made it up yet.", false);
    public DialogueLine NF4 = new DialogueLine("NF4", "Jumping around? Gravity approves.", false);
    public DialogueLine NF5 = new DialogueLine("NF5", "If you jump one more time, I'm logging it as a scientific experiment.", false);

    [Header("Block O: Playstyle & Economy")]
    public DialogueLine O1 = new DialogueLine("O1", "You've already got {n} coins. They don't bite—you're allowed to spend them.");
    public DialogueLine O2 = new DialogueLine("O2", "Why not check out the terminal? There's an upgrade there you could really use.", false);
    public DialogueLine O3 = new DialogueLine("O3", "Finally! I was starting to worry about your wallet.");
    public DialogueLine O4 = new DialogueLine("O4", "Another rocket material. I get that you need coins, but the rocket needs this more.", false);
    public DialogueLine O5 = new DialogueLine("O5", "Let me set that aside for the rocket checklist myself. We'll sell the rest.", false);
}
