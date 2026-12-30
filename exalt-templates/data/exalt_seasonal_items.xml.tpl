<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <Object type="0x1946" id="Character Changer LF">
    <Class>SeasonalitySwitcher</Class>
    <HelperDialog title="Convert to Non-Seasonal">Ready to move on? Convert your Seasonal character to Non-Seasonal and keep everything you've earned. New Seasons bring fresh challenges and better rewards, so you can always jump back in when you're ready.</HelperDialog>
    <Texture>
      <File>exaltLofiObjBig</File><Index>612</Index>
    </Texture>
    <Animation prob="1">
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>612</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>613</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>614</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>615</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>616</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>617</Index></Texture></Frame>
      <Frame time="0.2"><Texture><File>exaltLofiObjBig</File><Index>618</Index></Texture></Frame>
    </Animation>
    <Static />
    <Size>110</Size>
  </Object>
  <Object type="0x689e" id="Seasonal Vault Expansion">
    <Class>Equipment</Class>
    <DisplayId>Seasonal Vault Expansion</DisplayId>
    <Item />
    <Texture>
      <File>exaltLofiObj</File>
      <Index>0x21F</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>Expands your seasonal vault once. After the season ends, it expands your normal vault once. If you acquire this item with a non-seasonal character, it will expand your non-seasonal item vault.</Description>
    <ExtraTooltipData>
      <EffectInfo name="Caution" description="If this item is not consumed by the end of the season, it will turn into a Vault Chest Unlocker." />
    </ExtraTooltipData>
    <Sound>use_potion</Sound>
    <Activate>ExpandSeasonalVault</Activate>
    <Consumable />
    <Potion />
    <Soulbound />
    <SeasonalOnly />
    <SwapOnSeasonEnd>811</SwapOnSeasonEnd>
    <BagType>7</BagType>
    <feedPower>100</feedPower>
    <Track />
    <UniqueID />
    <Labels>EQUIPMENT,CONSUMABLE</Labels>
  </Object>
  <Object type="0x689f" id="Seasonal Potion Vault Expansion">
    <Class>Equipment</Class>
    <DisplayId>Seasonal Potion Rack Expansion</DisplayId>
    <Item />
    <Texture>
      <File>exaltLofiObj</File>
      <Index>0x11f</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>Expands your seasonal potion rack in 12 slots. Seasonal Potion Rack Slots do not get transferred over to the non-seasonal Potion Rack Slots and if unused, it gets destroyed at the end of the season.</Description>
    <Sound>use_potion</Sound>
    <Activate>ExpandSeasonalPotion</Activate>
    <Consumable />
    <Potion />
    <Soulbound />
    <SeasonalOnly />
    <BagType>7</BagType>
    <feedPower>100</feedPower>
    <Track />
    <UniqueID />
    <Labels>EQUIPMENT,CONSUMABLE</Labels>
  </Object>
  <Object type="0x471" id="Seasonal Forge Expansion">
    <Class>Equipment</Class>
    <DisplayId>Seasonal Forge Expansion</DisplayId>
    <Item />
    <Texture>
      <File>exaltLofiObj3</File>
      <Index>0xBC0</Index>
    </Texture>
    <SlotType>10</SlotType>
    <Description>Expands your seasonal Forge once. After the season ends, it expands your normal Forge Chest once. If you acquire this item with a non-seasonal character, it will expand your non-seasonal forge.</Description>
    <ExtraTooltipData>
      <EffectInfo name="Caution" description="If this item is not consumed by the end of the season, it will turn into a Forge Chest Unlocker." />
      <EffectInfo name="" description="The maximum cap for the Forge Vault is 80 slots - using this item will have no effect after this total is reached." />
    </ExtraTooltipData>
    <Sound>use_potion</Sound>
    <Activate slot="material">Unlock</Activate>
    <Consumable />
    <Potion />
    <Soulbound />
    <SeasonalOnly />
    <SwapOnSeasonEnd>1136</SwapOnSeasonEnd>
    <BagType>7</BagType>
    <feedPower>100</feedPower>
    <Track />
    <UniqueID />
    <Labels>EQUIPMENT,CONSUMABLE</Labels>
  </Object>
  <!--@exalt Object id="Seasonal Apple" type="0x68a5" from="equip" sha="cb057903" -->
  <!--@exalt Object id="Seasonal Chest coupon x1" type="0x9DC9" from="token" sha="9a85131d" -->
  <!--@exalt Object id="Seasonal Chest coupon x2" type="0x9DCA" from="token" sha="7af59637" -->
  <!--@exalt Object id="Seasonal Chest coupon x3" type="0x9DCB" from="token" sha="478bfaae" -->
  <!--@exalt Object id="Seasonal Chest coupon x4" type="0x9DCC" from="token" sha="1481565c" -->
  <!--@exalt Object id="Seasonal Chest coupon x5" type="0x9DCD" from="token" sha="a05fcd87" -->
</Objects>
<!-- Last modified by raymond at 3:22 AM EST December 30th, 2026 -->
