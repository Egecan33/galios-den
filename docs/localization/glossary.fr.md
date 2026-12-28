# Glossaire et style français

Not reviewed by a native French speaker yet (first pass by the developer's tooling).

## Style

- Dark fantasy à l'humour sec. Phrases courtes, idiomatiques, jamais du mot à mot. Une expression française qui tombe juste vaut mieux qu'un calque (« Vaches maigres », « Un pied dans la tombe », « Baroud d'honneur »).
- On tutoie le joueur (**tu**). Boutons et onglets à l'infinitif (« DESCENDRE », « FERMER ») ; consignes de combat à l'impératif (« TAPE », « GLISSE », « PARE »).
- **Le sexe des héritiers n'est jamais connu.** Pas de participe accordé avec une personne : la chronique est au passé simple (« {heir} tomba », « naquit », « épousa »), les fiches au nom (« Victime d'une goule », « Mort de vieillesse »), les adjectifs sont épicènes (« adulte », « jeune »). Pas de « il/elle », pas de point médian.
- Les surnoms suivent le modèle « Cœur de Lion » : un groupe nominal sans accord (« Kaan Tête de Mule », « Ayşe au Bouclier »).
- Ponctuation : espace insécable (U+00A0) avant **; : ! ? %** et à l'intérieur des guillemets « … » ; points de suspension … ; apostrophe droite ' comme dans le reste du jeu. L'outil d'assemblage pose les insécables, `LangRules` et `Translator` s'en chargent pour les textes recomposés.
- Nombres : 1 200 et 1,5 ; « 15 % ». Ordinaux : 1re, 2e, 3e (place, maison : féminin).
- Pluriel : 0 et 1 au singulier (« 0 mort », « 1 mort », « 2 morts »).
- Majuscules accentuées, toujours : « À », « É », « MALÉFICES ». Une seule majuscule dans un titre de page (« Arbre généalogique ») ; les lieux et les boss gardent les leurs.
- Le nom **Gabalio's Den** ne se traduit pas ; les noms de personnes et de maisons non plus.

## Articles et élisions dans les modèles

Un emplacement accepte des modificateurs, appliqués de gauche à droite (`Core/Locale/FrenchWords.cs`) :

| Modificateur | Effet | Exemple |
|---|---|---|
| `\|de` | de / d' ; du, des devant un article | `{heir\|de}` : « de Kaan », « d'Ayşe » |
| `\|le` | article défini selon le nom ; rien devant un nom propre | `{boss\|le}` : « le Colosse d'os », « Gabalio le Gardien » |
| `\|un` | article indéfini et minuscule pour une créature ; défini pour un boss | `{killer\|un\|de}` : « d'une goule », « de squelettes », « du Colosse d'os » |

Le genre et le nombre viennent du petit lexique de `FrenchWords` (créatures, boss, attaques, classes). Une nouvelle créature doit y entrer : un test le vérifie. Devant un objet, on contourne : « Trouvé : {item} ».

## Ce qui se traduit

Créatures, boss, lieux, objets, gènes, bâtiments, titres de musique : oui. Gabalio, personnes, maisons, noms du générique : non.

## Termes

| English | Français |
|---|---|
| den | antre (m) : « dans l'antre » |
| descent (a run) | descente |
| Descend (tab) / DESCEND | Descente / DESCENDRE |
| floor | étage : « étage 5 » |
| heir | héritier |
| bloodline | lignée |
| house (family) | maison : « Maison Ashgrove », « la maison » |
| family tree | arbre généalogique |
| generation / year | génération / an |
| chronicle | chronique |
| gate | porte |
| Gatekeeper Gabalio | Gabalio le Gardien |
| Ultimate Gabalio | Gabalio l'Ultime |
| Servant of Gabalio | Serviteur de Gabalio |
| boss | boss (invariable) |
| Boss Rush | Boss Rush (terme consacré) |
| Gauntlet | Calvaire |
| Daily / Daily Den | Du jour / Antre du jour |
| Classic | Classique |
| pact / Pact of Damnation | pacte / Pacte de damnation |
| condition / swear | condition / jurer |
| blight | fléau (« Fléau 12 ») |
| bounty | prime |
| shard | éclat |
| curse / Curses (tab) | maléfice / Maléfices |
| feat (tab) | Exploits |
| deed (daily task) | tâche |
| Today | Aujourd'hui |
| Renown | Renom |
| House Rank | Rang de maison |
| Sigil (currency) | Sceau, Sceaux |
| season | saison |
| heirloom | relique |
| crest / device / cloak / trail | blason / emblème / cape / sillage |
| parry | parer, parade / PARE |
| dodge | esquiver, esquive / ESQUIVE |
| counter | contre-attaque |
| slash | trancher / TRANCHE ; nom : coup |
| slash chain / beat of a chain | enchaînement / coup |
| enemy combo | assaut |
| stagger | sonner / SONNÉ |
| finisher | coup de grâce |
| tell / wind-up | annonce / élan |
| ring (timing) / Ring (slot) | anneau / Bague |
| PERFECT / GOOD / HIT / MISS | PARFAIT / BIEN / TOUCHÉ / RATÉ |
| GOOD hits (in a sentence) | un simple BIEN |
| Perfect window / Good window / dodge window | fenêtre du Parfait / fenêtre du Bien / fenêtre d'esquive |
| Whiff | coup dans le vide |
| Focus / Rage | Focus / Rage |
| HP | PV |
| health potion / rage potion | potion de soin / potion de rage |
| gold | or ; « +50 or » sur une étiquette, « 50 pièces d'or » dans une phrase |
| gear / item | équipement / objet |
| satchel / stash | besace / réserve |
| Armory | Arsenal |
| repair, mend / salvage / LEVEL UP | réparer / briser (en éclats) / AMÉLIORER |
| broken / durability | cassé / solidité |
| Common … Legendary | Commun, Peu commun, Rare, Épique, Légendaire |
| Shiny | Luisant |
| pack (shrine) / pull / PULL ONCE, PULL TEN | coffret / tirage / UN TIRAGE, DIX TIRAGES |
| shrine | sanctuaire |
| class | classe |
| Knight / Duelist / Brute / Alchemist / Bard | Chevalier / Duelliste / Brute / Alchimiste / Barde |
| Bulwark / Riposte / Quake / Transmute / Lullaby | Rempart / Riposte / Séisme / Transmutation / Berceuse |
| gene | gène |
| Gift / Burden / Quirk | Don / Fardeau / Manie |
| gene combo | duo de gènes, duo |
| Word-Blind / Tone-Deaf / Night-Blind / Colorblind / Nearsighted / Seasick | Cécité verbale / Sourde oreille / Cécité nocturne / Daltonisme / Myopie / Mal de mer |
| Manor / the Hall / Hearth | Manoir / Hall / Foyer |
| Barracks / Forge / Infirmary / Apothecary / Training Yard / Nursery / Family Vault / Map Room | Caserne / Forge / Infirmerie / Apothicaire / Cour d'armes / Nurserie / Caveau familial / Salle des cartes |
| Codex / lesson / tip | Codex / leçon / astuce |
| den event / event room | événement de l'antre / salle d'événement (SALLE sur une étiquette) |
| ESCAPE / ESCAPED / FALLEN | SORTIR / EN VIE / MORT |
| abandon | abandonner |
| wed / dowry / suitor / match | épouser / dot / prétendant / union |
| of age | adulte |
| teach / teacher / pupil / Lessons | enseigner, former / maître / élève / Leçons |
| cadet branch / of the blood / married in | branche cadette / du sang / par alliance |
| settings / credits / tips | réglages / générique / astuces |
| Reduced motion / Haptics | Animations réduites / Vibrations |
| DONE / CLOSE / BACK / CONTINUE / SKIP | FINI / FERMER / RETOUR / CONTINUER / PASSER |
| CLAIM / TAKEN, CLAIMED | EMPOCHER / EMPOCHÉ |
| board / FAIR / OPEN | classement / ÉQUITABLE / OUVERT |
| perk / tier, step | avantage / palier |
| legacy / boon | héritage / bienfait |
| boss spoils | dépouilles du boss |
| Second Wind | Second souffle |
| Might / Power (gear) | Vaillance / Puissance |
| tier of a House title | niveau (« Niveau II ») |

## Lieux et boss

| English | Français |
|---|---|
| The Crypt | La Crypte |
| The Hex Library | La Bibliothèque maudite |
| The Ossuary Forge | La Forge de l'ossuaire |
| The Shadow Court | La Cour des Ombres |
| The Deep | Les Tréfonds |
| Bone Colossus | Colosse d'os (le) |
| The Hexmother | Mère Maléfice (nom propre, sans article) |
| The Shade Knight | Le Chevalier de l'Ombre |
| The First Keeper | Le Premier Gardien |

## Attaques et consignes

| English | Français |
|---|---|
| Strike / Twin Strike / Shadow Strike | Frappe / Double frappe / Frappe de l'ombre |
| Heavy Slam / Charge / Sweep / Feint | Coup de massue / Charge / Balayage / Feinte |
| Flurry / Volley / Bomb / Weak Spot | Rafale / Salve / Bombe / Point faible |
| Grapple / Sigil (traced) / Chant | Étreinte / Glyphe / Cantique |
| TAP / TAP TAP / SWIPE / HOLD | TAPE / TAPE TAPE / GLISSE / MAINTIENS |
| MASH / WIGGLE / TRACE / REPEAT | MARTÈLE / DÉBATS-TOI / TRACE / RÉPÈTE |
| DODGE / FLICK / HIT THE SPOT / WAIT… TAP | ESQUIVE / RENVOIE / VISE LE POINT / ATTENDS… TAPE |
| tap (in a fight) / tap (in a menu) | taper / toucher |
| tek, dum (drum) | tek, doum |
| beat (drum) / OFF BEAT | temps / À CONTRETEMPS |
| guard (Flurry bar) | garde |
| ward | protection |

## Surnoms de classe

« Kaan the Knight » : « Kaan au Bouclier » ; Duelist : « à la Rapière » ; Brute : « la Brute » ; Alchemist : « l'Alchimiste » ; Bard : « au Luth ». Aucun ne trahit le sexe de la personne.

## Titres de maison

Au féminin, avec « maison » : l'Errante, l'Inébranlable, l'Intrépide, la Hardie, l'Abyssale, de la Saison, l'Immortelle.
