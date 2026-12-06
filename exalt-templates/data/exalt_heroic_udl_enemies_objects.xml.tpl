<Objects>
  <!--@exalt Object id="HUDL Septavius Summoner" type="0x3965" from="undeadLairObjects" sha="b109cb25" -->
  <Object type="0x3966" id="HUDL Septavius the Ghost God">
      <Enemy />
      <DisplayId>Septavius, Master of the Undead</DisplayId>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>undeadLairChars16x16</File>
        <Index>1</Index>
      </AnimatedTexture>
      <Portrait>
        <AnimatedTexture>
          <File>undeadLairChars16x16</File>
          <Index>1</Index>
        </AnimatedTexture>
      </Portrait>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>undeadLairChars16x16</File>
          <Index>2</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="2">
        <AnimatedTexture>
          <File>undeadLairChars16x16</File>
          <Index>8</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="3">
        <AnimatedTexture>
          <File>undeadLairChars16x16</File>
          <Index>12</Index>
        </AnimatedTexture>
      </AltTexture>
      <Animation id="4" prob="1" period="0">
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>81</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>82</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>83</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>84</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>85</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>86</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>87</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>88</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>89</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>90</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>91</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>92</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>93</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>94</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>95</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>96</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>97</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>98</Index>
          </Texture>
        </Frame>
        <Frame time="3">
          <Texture>
            <File>undeadLairObjects16x16</File>
            <Index>99</Index>
          </Texture>
        </Frame>
      </Animation>
      <NoCollisionWhenMovement />
      <HitSound>monster/ghost_god_hit</HitSound>
      <DeathSound>monster/ghost_god_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>100</Size>
      <MaxHitPoints>160000</MaxHitPoints>
      <Defense>25</Defense>
      <Flying />
      <Quest />
      <God />
      <StasisImmune />
      <StunImmune />
      <PetrifyImmune />
      <Level>1</Level>
      <Exp>4000</Exp>
      <BXP>20000</BXP>
      <NoArticle />
      <EventChestBoss />
      <TrackLoot />
      <KeepDamageRecord />
      <Projectile id="0">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>80</Speed>
        <Damage>75</Damage>
        <Size>80</Size>
        <LifetimeMS>1500</LifetimeMS>
        <ArmorPiercing />
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>UDL Brown Magic</ObjectId>
        <Speed>90</Speed>
        <Damage>40</Damage>
        <Size>100</Size>
        <LifetimeMS>2600</LifetimeMS>
        <MultiHit />
        <Boomerang />
        <FaceDir />
        <Amplitude>2</Amplitude>
        <Frequency>2.5</Frequency>
        <ConditionEffect duration="1">Quiet</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Yellow Star</ObjectId>
        <Speed>57</Speed>
        <Damage>65</Damage>
        <Size>100</Size>
        <LifetimeMS>3000</LifetimeMS>
        <MultiHit />
        <ConditionEffect duration="1.5">Unstable</ConditionEffect>
      </Projectile>
      <Projectile id="4">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>40</Speed>
        <Damage>160</Damage>
        <Size>80</Size>
        <LifetimeMS>6000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="5">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>70</Speed>
        <Damage>60</Damage>
        <Size>80</Size>
        <LifetimeMS>2000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="6">
        <ObjectId>UDL Blue Magic Big</ObjectId>
        <Size>120</Size>
        <Damage>80</Damage>
        <Speed>40</Speed>
        <LifetimeMS>4000</LifetimeMS>
        <FaceDir />
        <MultiHit />
        <Frequency>1.2</Frequency>
        <Amplitude>3.6</Amplitude>
      </Projectile>
      <Projectile id="7">
        <ObjectId>Doom Arrow</ObjectId>
        <Speed>80</Speed>
        <Damage>120</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="8">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>60</Speed>
        <Damage>75</Damage>
        <Size>80</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ArmorPiercing />
        <MultiHit />
      </Projectile>
      <Projectile id="9">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>100</Speed>
        <Damage>120</Damage>
        <Size>120</Size>
        <LifetimeMS>1500</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="10">
        <ObjectId>UDL Blue Magic Big</ObjectId>
        <Size>100</Size>
        <Damage>90</Damage>
        <Speed>40</Speed>
        <LifetimeMS>5000</LifetimeMS>
        <FaceDir />
        <MultiHit />
        <Frequency>1.6</Frequency>
        <Amplitude>1.3</Amplitude>
      </Projectile>
      <Projectile id="11">
        <ObjectId>Doom Arrow</ObjectId>
        <Speed>60</Speed>
        <Damage>120</Damage>
        <Size>90</Size>
        <LifetimeMS>2000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="12">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>20</Speed>
        <Damage>150</Damage>
        <Size>125</Size>
        <LifetimeMS>1500</LifetimeMS>
        <MultiHit />
        <SpeedClamp>120</SpeedClamp>
        <Acceleration>600</Acceleration>
        <AccelerationDelay>400</AccelerationDelay>
      </Projectile>
      <Projectile id="13">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>40</Speed>
        <Damage>180</Damage>
        <Size>80</Size>
        <LifetimeMS>6000</LifetimeMS>
        <TurnRate>-70</TurnRate>
        <MultiHit />
        <FaceDir />
      </Projectile>
      <Projectile id="14">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>40</Speed>
        <Damage>180</Damage>
        <Size>80</Size>
        <LifetimeMS>6000</LifetimeMS>
        <TurnRate>70</TurnRate>
        <MultiHit />
        <FaceDir />
      </Projectile>
      <Projectile id="15">
        <ObjectId>Septavius Projectile</ObjectId>
        <Speed>40</Speed>
        <Damage>180</Damage>
        <Size>80</Size>
        <LifetimeMS>6000</LifetimeMS>
        <MultiHit />
        <FaceDir />
      </Projectile>
      <Projectile id="16">
        <ObjectId>HUDL Septavius Slash</ObjectId>
        <Speed>40</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <FaceDir />
        <ArmorPiercing />
      </Projectile>
      <Projectile id="17">
        <ObjectId>HUDL Septavius Stab</ObjectId>
        <Speed>60</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <FaceDir />
        <ArmorPiercing />
      </Projectile>
      <Projectile id="18">
        <ObjectId>HUDL Septavius Slash</ObjectId>
        <Speed>80</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <FaceDir />
        <ArmorPiercing />
      </Projectile>
      <Projectile id="19">
        <ObjectId>HUDL Septavius Stab</ObjectId>
        <Speed>90</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <FaceDir />
        <ArmorPiercing />
      </Projectile>
      <HealthBarBoss radius="30" />
      <KillStat stat="UndeadKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,BOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,UNDEAD,GOD,HPSCALEONENTRY,AMULET_ROOKIE</Labels>
      <SpecialSpawn category="Bis">Adv Undead Lair Portal</SpecialSpawn>
      <SpecialSpawn category="Chef">Great Taco</SpecialSpawn>
      <SpecialSpawn category="PetCollector">Uncommon Spooky Egg</SpecialSpawn>
      <SpecialSpawn category="Generous">Quest Chest Item</SpecialSpawn>
      <SpecialSpawn category="NobleBoss">Court of Oryx Portal</SpecialSpawn>
      <SpecialSpawn category="Dimitus">Dimitus</SpecialSpawn>
      <SpecialSpawn category="Prismimic">Prismimic Summoner</SpecialSpawn>
      <SpecialSpawn category="MysteryStatPotion">Mystery Stat Pot</SpecialSpawn>
      <SpecialSpawn category="Colorful">Mystery Dye (Clothing)</SpecialSpawn>
      <SpecialSpawn category="ExaltedBanner">ExaltationBanner</SpecialSpawn>
      <SpecialSpawn category="AgentOfOryx_Armor">Agents of Oryx Shard x1</SpecialSpawn>
      <SpecialSpawn category="Souvenir_MID">Doom Bow</SpecialSpawn>
      <SpecialSpawn category="Shiny_MID">Doom Bow Shiny</SpecialSpawn>
      <SpecialSpawn category="Wanderer_Boss">Wander Portal Easy</SpecialSpawn>
      <SpecialSpawn category="SkinHunter" perPlayer="true">Possessed Staff Pet Stone</SpecialSpawn>
      <SpecialSpawn category="Key_Fairy" perPlayer="true">Key Fairy Easy</SpecialSpawn>
      <SpecialSpawn category="Mercenary_B">Mercenary B Dungeon</SpecialSpawn>
      <SpecialSpawn category="Leprechaun_Yellow">Yellow Leprechaun</SpecialSpawn>
      <SpecialSpawn category="Easter_Loot">Loot Bunny</SpecialSpawn>
      <SpecialSpawn category="Alien_Portals">Alien Portal Randomizer</SpecialSpawn>
      <SpecialSpawn category="SHADOW_OF_THE_LEGION">NMR Portal Spawner 2</SpecialSpawn>
      <Presentation>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep id="4">SetAnimation</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="HUDL Spirit Orb" type="0x3968" from="undeadLairObjects" sha="edc63bd1" -->
  <Object type="0x38c6" id="Heroic UDL Dropper">
      <Class>Character</Class>
      <Enemy />
      <NoMiniMap />
      <TrackLoot />
      <Texture>
        <File>invisible</File>
        <Index>0</Index>
      </Texture>
      <Exp>0</Exp>
      <ShadowSize>0</ShadowSize>
      <Size>0</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <SoulboundDust prob="1" dustMin="13" dustMax="24" seasonalBonus="0.15">redDust</SoulboundDust>
      <SoulboundDust prob="1" dustMin="38" dustMax="50" seasonalBonus="0.15">greenDust</SoulboundDust>
      <Labels>MINIBOSS,ENEMY,TRACKLOOT,DROPPER</Labels>
    </Object>
  <!--@exalt Object id="Heroic Lair Spectral Skeleton" type="0x396d" from="undeadLairObjects" sha="e5938a0a" -->
  <!--@exalt Object id="HUDL Ghost God" type="0x3669" from="undeadLairObjects" sha="d54a2b1c" -->
  <!--@exalt Object id="HUDL Spectre God" type="0x366a" from="undeadLairObjects" sha="aede78c7" -->
  <!--@exalt Object id="HUDL Phantom God" type="0x366b" from="undeadLairObjects" sha="c6495e85" -->
  <!--@exalt Object id="HUDL Construct Colossus" type="0x366c" from="undeadLairObjects" sha="899cbf8f" -->
  <!--@exalt Object id="HUDL Wraith" type="0x366d" from="undeadLairObjects" sha="97fb85ec" -->
  <!--@exalt Object id="HUDL Living Armor" type="0x366e" from="undeadLairObjects" sha="90770c23" -->
  <!--@exalt Object id="HUDL Hulking Mummy" type="0x366f" from="undeadLairObjects" sha="e48def2a" -->
  <!--@exalt Object id="HUDL Brown Slime" type="0x3670" from="undeadLairObjects" sha="4ea632d2" -->
  <!--@exalt Object id="HUDL Black Slime" type="0x3671" from="undeadLairObjects" sha="608f676d" -->
  <!--@exalt Object id="HUDL Skeletal Magistrate" type="0x3672" from="undeadLairObjects" sha="fa3cb503" -->
  <!--@exalt Object id="HUDL Giant Bat" type="0x3673" from="undeadLairObjects" sha="e36abe8e" -->
  <Object type="0x3664" id="HUDL Burst Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Burst Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>241</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>242</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>243</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>UDL White Magic</ObjectId>
        <Damage>130</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x3666" id="HUDL Blast Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Blast Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>244</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>245</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>246</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>UDL Pink Magic</ObjectId>
        <Damage>130</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x3668" id="HUDL Boomerang Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Boomerang Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>250</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>251</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>252</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>UDL Orange Magic</ObjectId>
        <Damage>130</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
        <Boomerang />
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x3679" id="HUDL Silence Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Silence Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>253</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>254</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>255</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>UDL Blue Magic</ObjectId>
        <Damage>80</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
        <ConditionEffect duration="3">Silenced</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x367a" id="HUDL Spiral Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Spiral Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>247</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>248</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>249</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>HUDL Purple Magic</ObjectId>
        <Damage>160</Damage>
        <Speed>60</Speed>
        <LifetimeMS>1400</LifetimeMS>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x367b" id="HUDL Split Trap">
      <Group>HLair Traps</Group>
      <Enemy />
      <DisplayId>Lair Split Trap</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>undeadLairObjects8x8</File>
        <Index>238</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>239</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>undeadLairObjects8x8</File>
          <Index>240</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <Invincible />
      <HealthBar>-1</HealthBar>
      <DrawOnGround />
      <NoMiniMap />
      <Projectile id="0">
        <ObjectId>HUDL Green Magic</ObjectId>
        <Damage>150</Damage>
        <Speed>80</Speed>
        <LifetimeMS>1000</LifetimeMS>
      </Projectile>
      <Labels>ENEMY</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="UDL Boss Candle" type="0x77ac" from="undeadLairObjects" sha="8abd04e3" -->
  <!--@exalt Object id="UDL Living Skeleton Trigger" type="0x77a1" from="undeadLairObjects" sha="852914df" -->
  <!--@exalt Object id="UDL Living Skeleton Animation" type="0x77a3" from="undeadLairObjects" sha="6f6e686c" -->
  <!--@exalt Object id="UDL Living Skeleton" type="0x77a4" from="undeadLairObjects" sha="c73bf2ba" -->
  <!--@exalt Object id="HUDL Treasure" type="0x3960" from="undeadLairObjects" sha="12d16d92" -->
  <!--@exalt Object id="HUDL Black Slime Large Ball" type="0x367c" from="undeadLairObjects" sha="af5c17e6" -->
  <!--@exalt Object id="HUDL Black Slime Small Ball" type="0x367d" from="undeadLairObjects" sha="f5728235" -->
  <!--@exalt Object id="HUDL Brown Slime Large Ball" type="0x394b" from="undeadLairObjects" sha="09c9b053" -->
  <!--@exalt Object id="HUDL Brown Slime Small Ball" type="0x394c" from="undeadLairObjects" sha="371d8080" -->
  <!--@exalt Object id="HUDL Phantom Eye" type="0x394e" from="undeadLairObjects" sha="aa789c03" -->
  <!--@exalt Object id="HUDL Phantom Bolt" type="0x394f" from="undeadLairObjects" sha="097f1f9d" -->
  <!--@exalt Object id="HUDL Spectre Chomp" type="0x3950" from="undeadLairObjects" sha="61bd473a" -->
  <!--@exalt Object id="HUDL Spectre Bolt" type="0x3951" from="undeadLairObjects" sha="a8a9ad1e" -->
  <!--@exalt Object id="HUDL Mummy Shot" type="0x3952" from="undeadLairObjects" sha="4bfeee9b" -->
  <!--@exalt Object id="HUDL Mummy Wave" type="0x3953" from="undeadLairObjects" sha="3d19db71" -->
  <!--@exalt Object id="HUDL Spectral Wave" type="0x3954" from="undeadLairObjects" sha="300cbd17" -->
  <!--@exalt Object id="HUDL Spectral Barrage" type="0x3955" from="undeadLairObjects" sha="6c3b621b" -->
  <!--@exalt Object id="HUDL Phantom Dagger" type="0x3956" from="undeadLairObjects" sha="5658b056" -->
  <!--@exalt Object id="HUDL Phantom Knife" type="0x3957" from="undeadLairObjects" sha="69d354bb" -->
  <!--@exalt Object id="HUDL Bat Flap" type="0x3958" from="undeadLairObjects" sha="991c3653" -->
  <!--@exalt Object id="HUDL Bat Beat" type="0x3959" from="undeadLairObjects" sha="eea883c4" -->
  <!--@exalt Object id="HUDL Colossus Star" type="0x395a" from="undeadLairObjects" sha="77f7b59b" -->
  <!--@exalt Object id="HUDL Colossus Blast" type="0x395b" from="undeadLairObjects" sha="adaa6276" -->
  <!--@exalt Object id="HUDL Spectral Wisp" type="0x395c" from="undeadLairObjects" sha="77b4eff0" -->
  <!--@exalt Object id="HUDL Spectral Bolt" type="0x395d" from="undeadLairObjects" sha="02e78a71" -->
  <!--@exalt Object id="HUDL Spectral Swipe" type="0x395e" from="undeadLairObjects" sha="f2d12883" -->
  <!--@exalt Object id="HUDL Spectral Slash" type="0x395f" from="undeadLairObjects" sha="3e38e8e2" -->
  <!--@exalt Object id="HUDL Septavius Slash" type="0x396b" from="undeadLairObjects" sha="934052da" -->
  <!--@exalt Object id="HUDL Septavius Stab" type="0x396c" from="undeadLairObjects" sha="bc30819b" -->
  <!--@exalt Object id="HUDL Spectral Skel Shot" type="0x396e" from="undeadLairObjects" sha="9d3ac8f3" -->
  <!--@exalt Object id="HUDL Skel Shot" type="0x396f" from="undeadLairObjects" sha="c9154fb1" -->
  <!--@exalt Object id="HUDL Purple Magic" type="0x3976" from="undeadLairObjects" sha="b036d340" -->
  <!--@exalt Object id="HUDL Green Magic" type="0x3977" from="undeadLairObjects" sha="14761589" -->
  <!--@exalt Object id="HUDL Spectral Bone" type="0x3978" from="undeadLairObjects" sha="20ff8167" -->
  <!--@exalt Object id="HUDL Living Armor Trigger" type="0x3963" from="undeadLairObjects" sha="bd632af6" -->
  <!--@exalt Object id="HUDL Living Armor Animation" type="0x3964" from="undeadLairObjects" sha="2c7e1d8d" -->
  <!--@exalt Object id="HUDL Boss Room Closer Up" type="0x3979" from="undeadLairObjects" sha="555a16a5" -->
  <!--@exalt Object id="HUDL Boss Room Closer Down" type="0x3a11" from="undeadLairObjects" sha="424b5853" -->
  <!--@exalt Object id="HUDL Bossroom Anchor" type="0x397b" from="undeadLairObjects" sha="18614433" -->
  <!--@exalt Object id="HUDL Boss Teleporter" type="0x397c" from="undeadLairObjects" sha="e8b8b13a" -->
  <!--@exalt Object id="Adv Undead Lair Portal" type="0x3962" from="undeadLairObjects" sha="191348b0" -->
</Objects>
<!-- Last modified by raymond at 12:52 AM EST December 6th, 2026 -->
