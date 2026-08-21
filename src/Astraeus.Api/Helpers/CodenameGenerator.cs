using System.Security.Cryptography;

namespace Astraeus.Api.Helpers
{
    /// <summary>
    /// Generates human-readable, deterministic codenames for projects and resources.
    /// Uses a combination of action verbs (prefixes) and object nouns (things) to create memorable names.
    /// Supports both random generation and stable hash-based generation for consistent naming.
    /// </summary>
    public class CodenameGenerator
    {
        /// <summary>
        /// Array of action verbs (gerunds) used as the first part of generated codenames.
        /// Contains approximately 500+ action words in alphabetical order.
        /// Examples: "accelerating", "dancing", "evolving", "traveling", etc.
        /// </summary>
        private static readonly string[] Prefixes =
        {
            "accelerating","aching","acting","adapting","advancing","aligning","amplifying","analyzing","answering","appearing",
            "applying","arching","arriving","ascending","asking","assembling","asserting","assisting","attacking","attempting",
            "attracting","avoiding","balancing","banging","barking","barreling","bathing","beaming","bearing","beating",
            "becoming","begging","believing","bending","blazing","bleeding","blending","blinking","blizzarding","blocking",
            "blooming","blowing","boiling","bolting","bouncing","bounding","breaking","breathing","brewing","bridging",
            "brightening","bringing","bristling","broiling","bubbling","building","bulging","burning","bursting","buzzing",
            "calculating","calling","calming","camping","capturing","carving","casting","catching","charging","chasing",
            "chatting","cheering","chilling","chiming","chomping","choosing","circling","claiming","clawing","cleaning",
            "climbing","clinging","closing","clouding","coiling","collapsing","collecting","colliding","coloring","combining",
            "coming","commanding","communicating","compiling","compressing","computing","conquering","connecting","constructing",
            "consuming","containing","controlling","cooking","cooling","copying","crackling","crashing","crawling","creating",
            "creeping","cringing","crisping","croaking","crossing","crumbling","crunching","crushing","crying","curling",
            "cutting","cycling","dancing","darting","dashing","decoding","decorating","defending","defining","delivering",
            "descending","designing","detecting","developing","digging","dilating","dimming","dipping","directing","disappearing",
            "discovering","disrupting","dissolving","diving","dodging","dominating","donating","doubling","dragging","draining",
            "drawing","dreaming","drifting","drilling","drinking","dripping","driving","dropping","drowning","drying",
            "echoing","editing","ejecting","elevating","emerging","emitting","empowering","enchanting","encoding","energizing",
            "enforcing","engaging","enhancing","enlarging","enriching","enrolling","ensuring","entering","enveloping","erasing",
            "erupting","escaping","establishing","evaporating","evolving","examining","executing","expanding","exploding","exploring",
            "exporting","extending","extracting","fading","failing","falling","fanning","fastening","fearing","feeding",
            "feeling","fetching","fighting","filtering","finding","finishing","firing","flailing","flaming","flapping",
            "flashing","flattening","flavoring","flickering","flinging","floating","flooding","flourishing","flowing","fluctuating",
            "flying","folding","following","forging","forming","freezing","frightening","frying","fueling","fulfilling",
            "gaining","galloping","gathering","generating","glancing","gliding","glimmering","glittering","glowing","going",
            "grabbing","grading","grafting","granting","grazing","greening","grinding","grinning","gripping","growing",
            "guiding","hammering","handling","hanging","happening","harboring","harvesting","hatching","hauling","healing",
            "hearing","heating","helping","hiding","highlighting","hiking","hissing","hitting","holding","hovering",
            "howling","hugging","humming","hunting","hurling","hurrying","illuminating","imagining","impacting","improving",
            "increasing","indexing","inflating","informing","initiating","injecting","innovating","inserting","inspecting","inspiring",
            "installing","integrating","interacting","intercepting","interfering","interpreting","interrupting","introducing","invading","inventing",
            "investing","invoking","ironing","isolating","jamming","jogging","joining","judging","jumping","justifying",
            "keeping","kicking","killing","kissing","knocking","knowing","landing","lasting","laughing","launching",
            "layering","leading","leaking","learning","leaping","leaving","lecturing","leveling","lifting","lighting",
            "liking","limiting","linking","listening","living","loading","locking","logging","looping","loosening",
            "loving","lowering","lurking","lying","magnifying","maintaining","making","managing","mapping","marching",
            "marking","marveling","masking","mastering","matching","measuring","melting","mending","merging","migrating",
            "mimicking","mining","mirroring","mixing","modifying","monitoring","moving","multiplying","murmuring","mutating",
            "naming","navigating","nearing","negotiating","nesting","nodding","noting","nudging","observing","obtaining",
            "occupying","opening","operating","optimizing","orbiting","organizing","originating","overcoming","overflowing","overloading",
            "overriding","painting","pairing","panning","parsing","passing","patrolling","pausing","peeling","peering",
            "pelting","perceiving","performing","persisting","persuading","phasing","piercing","piloting","pinging","pivoting",
            "placing","planning","planting","playing","pleading","plugging","plunging","pointing","polishing","popping",
            "pouring","powering","practicing","praising","pressing","pretending","printing","probing","processing","producing",
            "projecting","promising","propelling","protecting","proving","pulling","pulsing","pumping","punching","purring",
            "pushing","putting","quaking","qualifying","quantifying","questioning","quivering","racing","racking","radiating",
            "raising","rallying","ramming","ranging","ranking","rattling","reaching","reacting","reading","realigning",
            "realizing","rebooting","rebuilding","recalling","receiving","recharging","reckoning","recognizing","recording","recovering",
            "recreating","reducing","refining","reflecting","reforming","refreshing","refueling","regaining","regenerating","registering",
            "regretting","reinforcing","rejecting","relaxing","relaying","releasing","reloading","remaining","removing","rendering",
            "renewing","repairing","repeating","replacing","replying","reporting","representing","requesting","resisting","resolving",
            "responding","resting","restoring","resulting","resuming","retreating","returning","revealing","reversing","reviewing",
            "reviving","revolving","rewarding","riding","rising","risking","roaming","roaring","rocking","rolling",
            "rooting","rotating","rounding","rubbing","running","rusting","sailing","sanding","satisfying","saving",
            "scaling","scanning","scaring","scattering","scheduling","screaming","scribbling","scrolling","searching","securing",
            "seeing","seeking","selecting","sending","sensing","separating","serving","settling","shading","shaking",
            "shaping","sharing","shattering","shedding","shifting","shining","shivering","shocking","shooting","shopping",
            "shortening","shouting","shrinking","shrugging","shuffling","signaling","singing","sinking","sipping","sitting",
            "skating","sketching","skidding","skipping","slamming","slapping","slashing","sliding","slipping","slithering",
            "slowing","smashing","smiling","smoking","smoothing","snapping","sneaking","sniffing","snoring","snowing",
            "soaring","softening","solving","soothing","sorting","spacing","spawning","speaking","speeding","spelling",
            "spilling","spinning","spiraling","splitting","spoiling","spotting","spraying","spreading","springing","sprouting",
            "squeaking","squeezing","stabilizing","stacking","staining","stamping","standing","staring","starting","starving",
            "stashing","stating","staying","steaming","steering","sticking","stimulating","stirring","stomping","stopping",
            "storming","strengthening","stretching","striking","stringing","striving","stroking","structuring","struggling","studying",
            "stuffing","submerging","succeeding","sucking","suffering","suggesting","summoning","supercharging","supporting","surfing",
            "surging","surprising","surrounding","surveying","surviving","swapping","swarming","swaying","sweeping","swelling",
            "swimming","swinging","switching","symbolizing","syncing","tackling","tailing","taking","talking","taming",
            "tapping","targeting","tasting","teaching","tearing","teleporting","telling","tempting","tending","testing",
            "thawing","thinking","thrashing","thrilling","thriving","throwing","thundering","tightening","tilting","timing",
            "tinkering","tipping","tiring","tolerating","tossing","touching","tracking","trading","training","transforming",
            "translating","transporting","trapping","traveling","treating","trembling","trickling","triggering","trimming","tripping",
            "triumphing","trolling","trotting","trucking","trusting","trying","tugging","tumbling","tuning","turning",
            "twisting","typing","uniting","uplifting","updating","upgrading","uploading","uprooting","urging","using",
            "utilizing","vanishing","vaporizing","varying","venting","vibrating","viewing","visiting","voicing","volting",
            "voting","wading","waiting","walking","wandering","warming","warning","washing","wasting","watching",
            "wavering","weaving","weighing","welcoming","whirling","whispering","whistling","widening","wielding","wiggling",
            "winding","winking","winning","wiping","wishing","withdrawing","withering","wobbling","wondering","working",
            "wrapping","wrecking","wrestling","writing","yawning","yelling","yielding","zapping","zooming"
        };

        /// <summary>
        /// Array of concrete nouns and objects used as the second part of generated codenames.
        /// Contains approximately 400+ object words, including animals, natural elements, and abstract concepts.
        /// Examples: "tiger", "lightning", "crystal", "phoenix", etc.
        /// </summary>
        private static readonly string[] Things =
        {
            "acorn","adapter","airship","alarm","anchor","antenna","anvil","apple","archive","armor",
            "arrow","asteroid","atlas","atom","avocado","axe","backpack","badge","bagel","ball",
            "balloon","banana","bandage","barrel","basket","battery","beacon","bean","bear","beetle",
            "bell","bench","berry","bicycle","binder","bird","blade","blanket","blender","block",
            "boat","bolt","book","boombox","boot","bottle","box","bracelet","branch","bread",
            "bridge","broom","bucket","bug","bulb","bus","cable","cactus","cake","calculator",
            "camera","campfire","candle","cannon","canoe","cap","car","carpet","carrot","cart",
            "castle","cat","chain","chair","chalk","charger","cheese","cherry","chip","chisel",
            "chocolate","circuit","claw","clock","cloud","clover","coat","coconut","coin","comb",
            "compass","computer","cone","controller","cookie","copper","coral","couch","crab","crate",
            "crayon","crescent","crow","crystal","cup","cupcake","cursor","cushion","dagger","daisy",
            "data","deck","deer","desk","diamond","dice","dinosaur","disk","dog","doll",
            "donut","door","dragon","drawer","drill","drone","duck","eagle","earring","egg",
            "engine","envelope","eraser","feather","fern","file","filter","finch","finger","fire",
            "fish","flag","flame","flask","flower","flute","foam","folder","forest","fork",
            "frame","frog","fruit","funnel","galaxy","gamepad","gear","gem","ghost","giant",
            "giraffe","glacier","glass","glove","goat","goblet","gold","golem","goose","grain",
            "grape","graph","grass","grid","griffin","guitar","hammer","hamster","hat","hawk",
            "helmet","heron","hive","hook","horn","horse","hose","house","iceberg","icon",
            "igloo","ink","insect","island","jacket","jar","jelly","jet","jewel","jug",
            "kangaroo","kettle","key","keyboard","kite","kiwi","knife","koala","ladder","lake",
            "lamp","lantern","laptop","leaf","lemon","lens","lever","light","lion","lizard",
            "lock","log","lotus","magnet","map","marble","mask","meadow","melon","meter",
            "microchip","microscope","milk","mirror","mole","monkey","moon","mop","moss","mountain",
            "mouse","muffin","mug","mushroom","nail","nebula","needle","nest","net","nugget",
            "oak","oasis","ocean","octopus","olive","onion","orb","orchid","otter","oven",
            "owl","oxygen","package","pad","paddle","page","paint","pan","panda","panel",
            "paper","parrot","pebble","pegasus","pen","pencil","pepper","perfume","petal","phone",
            "piano","pickle","pig","pillar","pine","pipe","piston","pizza","planet","plank",
            "plate","plume","pocket","pod","pond","popcorn","portal","potato","pouch","pump",
            "pumpkin","pyramid","quartz","quill","rabbit","raccoon","raft","rail","rain","raven",
            "razor","reef","remote","rhino","ribbon","ring","river","robot","rock","rocket",
            "root","rope","rose","router","ruby","saddle","sail","salad","sand","sapling",
            "satellite","saucer","scale","scanner","scarf","scorpion","screw","scroll","seal","seed",
            "shell","shield","ship","shoe","shovel","shrimp","signal","sink","sketch","skull",
            "sky","sled","slime","sloth","slug","smoke","snake","snow","soap","sock",
            "soda","solar","spade","spark","sphere","spider","spike","spoon","spring","sprout",
            "square","squid","stack","stamp","star","statue","steam","steel","stone","stool",
            "storm","stove","straw","stream","string","stripe","sugar","sun","sunflower","surfboard",
            "swamp","sword","table","taco","tag","tank","tape","telescope","tent","thorn",
            "thread","thunder","tiger","tile","tin","tire","toast","tome","tool","torch",
            "tornado","tower","toy","tractor","train","tree","trident","trophy","truck","tub",
            "turtle","twig","umbrella","unicorn","valve","vase","vector","vine","violin","viper",
            "volcano","wallet","wand","warrior","water","wave","web","wheel","whisk","whistle",
            "wind","window","wing","wolf","wrench","yarn","yeti","zebra","zeppelin","zero",
            "zinc","zipper","zodiac","zoo"
        };

        /// <summary>
        /// Lock object for thread-safe random number generation.
        /// Ensures that multiple concurrent calls to <see cref="Generate"/> use synchronized access to RNG.
        /// </summary>
        private static readonly object _lock = new();

        /// <summary>
        /// Generates a random codename by selecting random entries from prefixes and things arrays.
        /// Uses cryptographic random number generation for the seed if not provided.
        /// Thread-safe via internal locking mechanism.
        /// </summary>
        /// <param name="seed">Optional seed value for reproducible generation. If null, uses cryptographic randomization.</param>
        /// <returns>A codename in the format "prefix-thing" (e.g., "dancing-tiger").</returns>
        /// <exception cref="InvalidOperationException">Thrown if the prefix or thing list is empty.</exception>
        public static string Generate(int? seed = null)
        {
            if (Prefixes.Length == 0)
                throw new InvalidOperationException("Prefix list is empty.");

            if (Things.Length == 0)
                throw new InvalidOperationException("Thing list is empty.");

            // Use provided seed or generate a cryptographically random seed for unpredictable codenames
            int actualSeed = seed ?? RandomNumberGenerator.GetInt32(int.MaxValue);

            // Lock ensures thread-safe access to Random instance (which is not thread-safe)
            lock (_lock)
            {
                var rng = new Random(actualSeed);

                // Select random prefix and thing from their respective arrays
                var prefix = Prefixes[rng.Next(Prefixes.Length)];
                var thing = Things[rng.Next(Things.Length)];

                // Combine with hyphen to create the final codename
                return $"{prefix}-{thing}";
            }
        }

        /// <summary>
        /// Generates a deterministic codename based on a project name.
        /// Uses a stable hash function to ensure the same project name always produces the same codename.
        /// Useful for consistent naming of resources derived from the same project.
        /// </summary>
        /// <param name="projectName">The project name to generate a codename for.</param>
        /// <returns>A consistent codename derived from the project name hash.</returns>
        /// <exception cref="ArgumentException">Thrown if project name is null, empty, or whitespace.</exception>
        public static string GenerateFromProject(string projectName)
        {
            if (string.IsNullOrWhiteSpace(projectName))
                throw new ArgumentException("Project name cannot be empty.", nameof(projectName));

            // Compute stable hash from project name to ensure consistent codename generation
            int seed = GetStableHash(projectName);

            // Generate codename using the computed seed
            return Generate(seed);
        }

        /// <summary>
        /// Computes a stable hash code from a string using a simple polynomial rolling hash algorithm.
        /// The hash is deterministic and produces the same value for identical input strings.
        /// Uses unchecked arithmetic to allow overflow (standard behavior for hash functions).
        /// </summary>
        /// <param name="input">The string to hash.</param>
        /// <returns>An absolute value hash code suitable for use as a random seed.</returns>
        /// <remarks>
        /// Hash formula: hash = 23 * 31 + char_value for each character.
        /// The magic numbers 23 and 31 are common for polynomial hash functions.
        /// Math.Abs() ensures a positive seed value for Random initialization.
        /// </remarks>
        private static int GetStableHash(string input)
        {
            unchecked
            {
                // Initialize hash with prime number 23
                int hash = 23;

                // Process each character: multiply hash by prime 31 and add character value
                foreach (char c in input)
                    hash = hash * 31 + c;

                // Return absolute value to ensure positive seed
                return Math.Abs(hash);
            }
        }
    }
}
