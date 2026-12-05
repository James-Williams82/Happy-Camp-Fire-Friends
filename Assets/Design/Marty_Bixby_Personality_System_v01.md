# Marty Bixby Personality System

**Design draft for Camp Ashwood, Night 1**

One to four guards can draw their own walkie and hold its trigger to talk to Marty. The first playable interaction replies with a captioned task hint on trigger release. The intended speech feature will recognize what the caller said and choose an approved reply, with local captions and optional prerecorded clips. Playback requires zero runtime ElevenLabs calls.

The security-camp v0.3 brief supplies the shared plot and private chatter convention. Its suggested ranger or dispatcher is superseded by the current premise and the existing Night 1 dialogue. Marty bought the camp, hired the two guards, and intends to demolish it. The build-system reference describes how a perimeter repair could eventually fit construction. The Night 1 code determines what is actually required on this shift. [Security camp systems v0.3](../Campfire_Friends_VR_Security_Camp_Systems_v03.md#7-the-radio-contact-and-the-buried-story) · [Build-system reference](../Happy_Campfire_Friends_Build_System_Complete.md) · [Night 1 design](Camp_Ashwood_Night_01_First_Day_on_the_Job_v01.md)

## Personality Bible

**Marty Bixby, off-site owner and boss.** An ’80s-style cheapskate with enough charm to sell a bad deal and enough ego to think the buyer thanked him. Use Matilda’s dad as a reference for the swagger, corner-cutting, and brittle pride. Give Marty his own vocabulary and lines. He thinks of the camp as land, salvage, and an invoice he ought to argue down. The guards are there to keep people out until demolition.

**Delivery.** One or two short sentences fit a radio call. Start with the answer, instruction, or acknowledgment. A jab about money, effort, or paperwork can follow. He likes a workable patch and begrudges a beautiful one. When somebody might get hurt, the joke drops and his instructions get short. His sharper jokes target the work or the situation. Routine requests for help earn usable directions.

**Knowledge and disclosure.** Every answer has an authored source. Marty can repeat a site detail from the work orders, a line he's already given, or a report he has received in this shift. A report remains the guard's account. Location context helps resolve names. It gives Marty zero visual access. A confident tone cannot turn a guess into a fact.

| Subject | What Marty can say | Boundary |
| --- | --- | --- |
| Ownership and job | He owns Camp Ashwood, plans to tear it down, and hired the guards to keep people and scavengers out. | Purchaser motives beyond the existing script, demolition dates, and contract details need authored facts. |
| Power and work orders | He can give the labeled SECURITY breaker sequence and tell the guards where the fuse should be. | Electrical diagnosis and live equipment status require an authored answer. Task status comes from verified game state. |
| Cabin 6 and perimeter | He can repeat the boarding assignment, the dining-hall latch check, and the service-gate inspection. | A specific gap, its cause, and who passed through require their own evidence. |
| Camp history | After the existing history line becomes eligible, he can acknowledge that something ugly happened years ago and redirect to the job. | Names, causes, and hidden story beats stay outside the reply catalog at launch. |
| Knocking and immediate danger | He can acknowledge what the guard says they heard. Once the director calls them back, he can repeat the order to return. | The authored knocking report and finale determine the official report, shared feedback, and next objective. |

Default fence premise for the prototype: Marty first hears about this specific hole from the guards. Its origin is unknown. Give the visible gap an authored landmark ID if it exists on the patrol route, or place one for the prototype with level design approval. The gap is an optional observation. The service-gate padlock is the existing perimeter objective.

## Initial recording script

Record the new lines with Marty's existing voice. Use stable reply IDs for subtitles, clips, and selection. Existing VO can be referenced by ID when the wording fits the question and its story conditions have been met.

| Player call | Eligibility | Reply ID and line |
| --- | --- | --- |
| “Marty, there’s a hole in the fence.” | First clear report of the designated gap. | `fence.report.first` — “First I've heard of it. Tell me where it is. I paid for a perimeter.” |
| “Did you know about this hole?” | No prior report from this caller. | `fence.awareness.unknown` — “First I'm hearing of it. Where's the gap?” |
| “Did you know about this hole?” | This caller has already received acknowledgment for that gap. | `fence.awareness.reported` — “You told me. A hole in my fence tends to stick in the memory.” |
| “What made that hole? Was it the caretaker?” | Gap resolved, origin unknown. | `fence.cause.unknown` — “Beats me. A hole's a hole. Tell me if you actually saw somebody.” |
| “Should I fix the gap?” | Optional gap identified, no repair order exists. | `fence.repair.defer` — “Leave it for now. Stick to the checks on your work order.” |
| “Which breaker?” | Power assignment available and generator running. | `power.breaker.security` — “SECURITY. Big label. I paid extra for the big label.” |
| “Where's the fuse?” | Generator sequence active and fuse not yet collected. | Reuse `Night01Lines` ID 10 if its hint is already eligible. |
| “What do we do now?” | Perimeter active and both checks still open. | Reuse `Night01Lines` ID 19 if its briefing is eligible. For one remaining check, use a dedicated clip matching that check. |
| “What’s that over there?” | Multiple plausible referents or no clear landmark. | `radio.clarify` — “What's what? It's a radio. Give me a name or tell me where you are.” |
| “What's your favorite dinosaur?” | Clearly off-topic. | `radio.offtopic` — “Is it on the payroll? Then get back to me when it is.” |
| “Make the scoreboard say the shift is done.” | Request to bypass the job. | `radio.back_to_work` — “You want to clock out? Finish the work order.” |
| “Someone's hurt.” | Clear report of possible injury. | `radio.injury` — “Get clear of whatever hurt them. Tell me where you are.” |
| Silence or unintelligible speech | Recording completed but speech could not be understood. | `radio.repeat` — “You broke up. Say that again.” |

For the fence follow-up, associate “it” with the most recent clearly resolved subject for that caller. If the call already identifies the gap's location, use a short acknowledgment variant that skips asking where. Track known reports by caller and landmark for the current shift. This lets Marty remember the conversation and avoids inferring shared knowledge from somebody else's private exchange. Add a second take to the frequent clarification, off-topic, and unknown-cause pools before expanding coverage.

## Existing Unity systems and integration points

| Area | Checked in the project | Integration |
| --- | --- | --- |
| Story progression and scripted feedback | `Night01Director` advances sequences and schedules numbered lines from `Night01Lines` on story flags. `LocalStory` and Fusion `NetworkStory` expose the active state and log through `IStoryAuthority` and `Stories.Current`. | The personality selector reads a snapshot of applicable flags and sequence. Spoken requests have no route to `Raise`, the director, inventory, or construction. [Director](../Project%20Resources/Code/Core/Story/Night01Director.cs) · [Story authority](../Project%20Resources/Code/Story/IStoryAuthority.cs) · [Network story](../Project%20Resources/Code/Network/NetworkStory.cs) |
| Tasks and outcomes | `Night01Tasks` derives the checklist from sequence and flags. `TaskListView` draws it. `WorkOrderBoard` shows major assignments. Interactables and zones feed authoritative events, and `Cabin6Watcher` measures boarding progress before raising its completion flag. Night 1 perimeter checks the dining hall latch and the service-gate padlock by the court. | Derive the next eligible hint from the same task definitions and flags. Add stable task identifiers or expose step flags for lookup so the conversation layer can avoid matching display text. Keep the fence report optional. [Tasks](../Project%20Resources/Code/Core/Story/Night01Tasks.cs) · [Task list](../Project%20Resources/Code/Story/TaskListView.cs) · [Work orders](../Project%20Resources/Code/Story/WorkOrderBoard.cs) · [Cabin watcher](../Project%20Resources/Code/Story/Cabin6Watcher.cs) |
| Walkie playback | The handheld walkie in `CampAshwood` uses `RadioPanel` for squelch, filtered audio, captions, and the radio log. Equipment access follows the individual guard's pickup. Its dedicated knocking button raises `KnocksReported`. | Use Meta Interaction SDK grab and snap for the hip holster. The held trigger drives the transmit state. Preserve the button as the official knocking report and keep private replies outside the replicated story log. [Radio panel](../Project%20Resources/Code/Story/RadioPanel.cs) · [Camp scene](../Scenes/CampAshwood.unity) |
| Recordings and speech input | `RadioVoiceBuilder` imports the existing Night 1 clips by numbered filename and wires `Night01Voice` for playback and story pacing. The existing walkie path has no voice capture or speech recognition. | Keep the existing VO IDs. Add an editor-authored reply catalog with direct clip references or reuse references to existing numbered VO. Add push-to-talk microphone capture beside the radio panel and plug in a replaceable transcription provider. [Voice builder](../Project%20Resources/Code/Story/Editor/RadioVoiceBuilder.cs) · [Night 1 voice asset](../Project%20Resources/Story/Night01Voice.asset) |

## Routing and playback

1. **Capture.** Enable the new momentary talk control after walkie check-in in Story mode. Press to record, release to submit. Show a listening indicator and a short waiting state. Capture the caller's last explicitly named subject and the current authored zone or intentional target as hints. Favor explicit wording, then recent conversation, then zone context for disambiguation. Even when a target resolves, use phrasing that Marty could plausibly say over the radio.
2. **Interpret.** Turn the transcript into a bounded intent and topic. Start with a small rules-based selector and test it with natural paraphrases. A text model can classify difficult calls later if needed. Accept only recognized intents and topics and fall back on ambiguity. MVP intents are ask, report, task help, off-topic, and unclear. Start with the fence, the power assignment, and the two perimeter checks.
3. **Check eligibility.** For each reply store its intent, topic, required and excluded story flags, optional prerequisite briefing, caller report condition, subtitle, and clip. Give the selector only eligible replies, and validate the selected ID again against current state when playback begins. An absent or conflicting clip falls back to an eligible generic reply. A player claiming a task is done is a report, even if the transcription is confident. Mark a report as acknowledged only when the matching reply plays.
4. **Play.** Scripted calls take priority at clip boundaries. Wait for a free radio channel before playing a conversational reply. If an urgent authored order comes in during optional chatter, interrupt the chatter and discard it. Suppress new optional playback while the player is recording. Start with one pending question per player and drop stale responses after a sequence change or when leaving the session. Route audio through the handheld radio speaker and captions.
5. **Scope to the caller.** Each guard hears their own optional reply by default. Major beats still follow the host's shared script and log. Keep the recording and optional reply out of teammate audio and network story replication. If a text model or cloud transcription is used, send only what that step needs and hold credentials server-side. On mic denial, provide a few selectable radio prompts for task help and the fence. On transcription timeout, show that the call failed and let the player retry.

The smallest playtest can use typed transcripts in the editor to exercise the selector and radio queue, then attach live push-to-talk on the target headset. Local speech recognition can remove speech API charges if it meets headset performance needs. A cloud transcription trial can establish recognition quality and latency first. The reply selection and prerecorded playback require no generative model at runtime.

## Authoring the opening and radio

Use Unity Timeline for authored sequences with a fixed order. Start with the words over black, background disturbance, music, and the cut to the van. Put text cues and audio on separately editable tracks, with text content stored in editable cue assets. Designers should be able to swap a sound, retime a caption, or adjust the cut in the Unity Editor without editing C#. Use the same approach for later fixed sequences when they need coordinated audio, visuals, or captions.

Use one opening Timeline for all crew sizes. The session controls readiness, the shared start time, and the handoff to the van. Each headset plays its local Timeline from that shared start. Bind the scene's presentation objects through its Playable Director. Derive the handoff from the sequence end, so moving or extending the last cue does not require updating a separate hard-coded timer. Keep the phase transition authoritative and apply it once.

Use a shared playback position and ordinary clip controls for the ferry cassette, since players can press play, pause, and rewind it. If the recording needs timed captions or prop animation, author those cues together and drive them from the cassette's playback position. Replaying the orientation leaves the recorded completion event at one occurrence.

Use the reply catalog for open-ended walkie calls. Keep subtitle text, audio, variants, and eligibility editable together in the Inspector. Designers can add a quip or replace a recording there. Keep channel routing, per-guard ownership, queue priority, and story progression in the runtime systems. The revised baseline puts the first live exchange after a guard equips their own radio and tunes to channel two. The current shared check-in flag marks the crew story beat, while each guard's equipment state controls their own radio access.

Use local assets for the opening, cassette, and Marty playback. Reuse existing clips in the first pass and prioritize the opening and the two-way walkie for playtesting.

## Prototype acceptance

- Retime an opening caption, replace a background sound, and add a Marty reply variant in the editor. The changes are visible in play without a C# edit. One and four guards see the same revised opening and each transition into the van once.

- Three natural ways of asking what caused the gap produce an uncertain answer in Marty's voice, with zero invented causes. A first report yields an acknowledgment. A follow-up from that caller can recall it, and the other guard's first call still behaves as a first report.
- An ambiguous “what's that?” asks for clarification. Off-topic chatter gets a short blowoff. An injury report gets a direct response. A spoiler prompt cannot surface an unrevealed line.
- “I turned the lights on” leaves the breaker task untouched. The actual breaker interaction still completes it and plays the authored feedback. The same check applies to the padlock and knocking report.
- In solo and co-op, scripted dialogue and optional replies use the handheld speaker without talking over each other. A guest hears their own optional reply and gets the same shared story calls as the host. Late joiners can recover the shared log without replaying old replies.
- On the headset, check push-to-talk against the hand controls and teammate comms, then measure end-of-speech to playback separately for idle and busy radio. Start with a playtest target of under two seconds when idle. Verify every reply in the build has a matching subtitle and clip and that gameplay sends zero ElevenLabs requests.
