\# Paw Path – Analytics Event Plan



\## Custom Events



| Event | Parameters (Type) | Question |

|---|---|---|

| home\_viewed | unlocked\_level (int) | How many players reach Home? |

| level\_started | level\_number (int) | Which levels do players start? |

| cat\_launched | level\_number (int) | Do players use the core mechanic? |

| level\_completed | level\_number (int), reward (int) | Which levels do players complete? |

| level\_failed | level\_number (int) | Where do players struggle? |

| upgrade\_purchased | upgrade\_level (int), price (int) | Do players purchase upgrades? |

| config\_assigned | assignment\_id (string), win\_reward (int) | Which configuration did players receive? |



\## Funnel



home\_viewed → level\_started → cat\_launched → level\_completed



\*\*Goal:\*\* Identify where players drop out before completing a level.

