export const en = {
  app: { name: "Emergency Support", bnName: "জরুরি সহায়তা", tagline: "Ask for help. Watch it arrive." },
  disclaimer: "Independent project. Not an official government service. In danger to life, call 999 first.",
  common: {
    skip: "Skip to content", loading: "Loading…", retry: "Try again", cancel: "Cancel", save: "Save", back: "Back", next: "Next", done: "Done",
    close: "Close", search: "Search", all: "All", none: "None", yes: "Yes", no: "No", optional: "optional", required: "required", more: "More",
    callNow: "Call {{number}}", logout: "Sign out", login: "Sign in", register: "Create account", language: "Language", unknown: "Unknown", minutesAgo: "{{n}} min ago", justNow: "just now", hoursAgo: "{{n}} h ago", daysAgo: "{{n}} d ago",
    min: "min", sec: "sec", prev: "Previous", page: "Page {{n}} of {{total}}", results: "{{n}} results", noResults: "Nothing here yet.", error: "Something went wrong.",
    offline: "You are offline. We will reconnect automatically.", confirm: "Are you sure?", you: "You", live: "Live", copy: "Copy link", copied: "Link copied",
    share: "Share", call: "Call", directions: "Directions", open: "Open", view: "View", refresh: "Refresh", filter: "Filter", reset: "Reset", send: "Send", add: "Add", create: "Create", change: "Change", km: "{{n}} km"
  },
  nav: {
    home: "Home", help: "Ask for help", requests: "My requests", numbers: "Emergency numbers", how: "How it works", demo: "Try the demo", profile: "Profile",
    jobs: "My jobs", history: "History", console: "Console", map: "Live map", responders: "Responders", reports: "Reports", users: "People", audit: "Activity log",
    notifications: "Notifications", about: "About"
  },
  landing: {
    kicker: "Bangladesh · Emergency help",
    title: "Ask for help in two taps. Watch it come to you.",
    sub: "Tell us what is happening and where. A control-room operator checks it and sends the nearest helper. You see every step, live, on your phone.",
    cta: "Ask for help", ctaDemo: "Try the demo", callFirst: "In danger to life? Call 999 first.", callFirstSub: "This site does not replace the national 999 service.",
    howTitle: "How it works", howSub: "Three simple steps. No training needed.",
    steps: [
      { t: "Tell us what happened", d: "Pick the kind of emergency, share your location, and write a line or two. It takes about a minute." },
      { t: "We check and send help", d: "An operator reads your request and offers it to the nearest responder who is free." },
      { t: "Watch help arrive", d: "See who is coming, how close they are, and every update, until the job is done." }
    ],
    typesTitle: "What you can ask for", typesSub: "Pick the closest match. The operator can change it later.",
    rolesTitle: "See it from every side", rolesSub: "Open the system as a citizen, a responder or a control-room operator. No sign-up needed.",
    roleCitizen: { t: "I need help", d: "Report an emergency, follow the helper on a map, and share the link with family." },
    roleResponder: { t: "I am a responder", d: "Get a job card on your phone. Accept, set off, arrive, finish. Big buttons, no clutter." },
    roleOperator: { t: "I run the control room", d: "A live queue, a map and suggested helpers with the reason for each suggestion." },
    startAs: "Start as {{role}}",
    numbersTitle: "Emergency numbers in Bangladesh", numbersSub: "Save these. Tap a number to call from your phone.",
    tipsTitle: "While you wait for help", tipsSub: "Short, calm steps that keep people safer.",
    faqTitle: "Questions people ask",
    faq: [
      { q: "Is this the real 999 service?", a: "No. This is an independent project and is not run by the government. In a real emergency, call 999 first." },
      { q: "Do I need an account to ask for help?", a: "Yes, a free one. It lets responders call you back and lets you see your request later. It takes under a minute." },
      { q: "What happens to my location?", a: "Only the operator and the assigned helper see it, and only for your request. You can type an address instead of sharing GPS." },
      { q: "Can I look around without signing up?", a: "Yes. Use the buttons under \"See it from every side\". Each one opens a 30-minute session." }
    ],
    madeBy: "Made by Md. Fahim Karim", source: "Source code"
  },
  tour: {
    title: "Welcome", skip: "Skip", dontShow: "Don't show this again", start: "Get started", next: "Next", back: "Back", reopen: "How it works", step: "Step {{n}} of {{total}}",
    cards: [
      { t: "What is this?", d: "A simple way to ask for emergency help in Bangladesh and follow what happens next, on your phone." },
      { t: "How does it work?", d: "You send a request. An operator checks it and sends the nearest helper. You watch them come to you." },
      { t: "What do we need from you?", d: "What is happening, where you are, and a phone number. That is all." },
      { t: "Please remember", d: "If life is in danger, call 999 first. This site is an independent project, not an official service." }
    ]
  },
  numbers: {
    national: { n: "National Emergency Service", d: "Police, fire service and ambulance. Free, 24 hours." },
    fire: { n: "Fire Service & Civil Defence", d: "Fires, rescue and building collapse." },
    women_children: { n: "Violence against women and children", d: "Helpline for abuse and violence. Free, 24 hours." },
    child: { n: "Child helpline", d: "For children who need help or protection." },
    health: { n: "Health call centre (DGHS)", d: "Medical advice from the Directorate General of Health Services." },
    info: { n: "National information service", d: "Government service information and complaints." },
    weather: { n: "Weather and disaster warning", d: "Cyclone, flood and weather information." },
    group: { emergency: "Emergency", protection: "Women and children", health: "Health", information: "Information" },
    note: "Numbers taken from public government sources. Please check with official channels if a number does not connect."
  },
  tips: {
    fire: { t: "Fire", d: "Get out, stay out. Stay low under smoke. Never use a lift. Call 999 or 102 from outside." },
    medical: { t: "Someone is hurt or ill", d: "Keep them still and warm. Do not give food or water. Press firmly on heavy bleeding with a clean cloth." },
    accident: { t: "Road accident", d: "Switch on hazard lights. Do not move an injured person unless there is fire. Share the exact road or landmark." },
    flood: { t: "Flood or cyclone", d: "Move to higher ground or the nearest shelter. Switch off power. Keep your phone charged and your papers dry." },
    water: { t: "Someone in water", d: "Shout and call for help. Throw something that floats. Do not jump in unless you are a trained swimmer." },
    safety: { t: "You do not feel safe", d: "Move to a place with other people. Call 999, or 109 if the danger is to a woman or child." }
  },
  cat: {
    Medical: "Medical or ambulance", Fire: "Fire", Police: "Police or crime", Accident: "Road accident", Disaster: "Flood, cyclone or disaster", Other: "Something else",
    WomenChildSafety: "Women and child safety", MissingPerson: "Missing person", WaterRescue: "Water rescue"
  },
  catShort: {
    Medical: "Medical", Fire: "Fire", Police: "Police", Accident: "Accident", Disaster: "Disaster", Other: "Other", WomenChildSafety: "Women & child", MissingPerson: "Missing", WaterRescue: "Water"
  },
  prio: { Low: "Low", Medium: "Medium", High: "Urgent", Critical: "Critical" },
  unit: { Ambulance: "Ambulance", Fire: "Fire crew", Police: "Police", Rescue: "Rescue team" },
  avail: { Available: "Available", Busy: "Busy", OffDuty: "Off duty" },
  status: {
    Submitted: "Request received", Triaged: "Checked, finding a helper", Dispatched: "A helper said yes", EnRoute: "Help is on the way", OnScene: "Helper has arrived",
    Resolved: "Done", Closed: "Closed", Rejected: "Could not be acted on", Cancelled: "Cancelled"
  },
  statusShort: {
    Submitted: "New", Triaged: "Checked", Dispatched: "Accepted", EnRoute: "On the way", OnScene: "On scene", Resolved: "Resolved", Closed: "Closed", Rejected: "Rejected", Cancelled: "Cancelled"
  },
  event: {
    Submitted: "Request received", Triaged: "Checked by an operator", PriorityChanged: "Urgency changed", Offered: "Offered to a helper", OfferCancelled: "Offer withdrawn",
    Accepted: "A helper said yes", Declined: "A helper could not take it", EnRoute: "Helper set off", OnScene: "Helper arrived", Resolved: "Marked as done", Closed: "Closed",
    Rejected: "Closed without action", Cancelled: "Cancelled", Unassigned: "Helper changed", Note: "Operator note"
  },
  assign: { Offered: "Waiting for your answer", Accepted: "Accepted", Declined: "Declined", EnRoute: "On the way", OnScene: "On scene", Completed: "Completed", Cancelled: "Cancelled" },
  auth: {
    loginTitle: "Welcome back", loginSub: "Sign in to see your requests.", email: "Email", password: "Password", remember: "Keep me signed in",
    noAccount: "New here?", haveAccount: "Already have an account?", registerTitle: "Create your free account", registerSub: "So helpers can reach you and you can follow your requests.",
    fullName: "Full name", phone: "Mobile number", phoneHint: "Example: 01712 345678", passwordHint: "At least 8 characters, with a number",
    or: "or", demoTitle: "Just looking around?", demoSub: "Open the system without signing up. Sessions last 30 minutes.",
    errors: {
      bad_credentials: "The email or password is not correct.", locked: "Too many tries. Please wait 10 minutes and try again.", inactive: "This account is switched off. Please contact an administrator.",
      email_taken: "An account with this email already exists.", weak_password: "Use at least 8 characters and include a number.", rate: "Too many attempts. Please wait a minute.",
      demo_unavailable: "The demo is starting up. Try again in a few seconds.", demo_readonly: "This is a shared demo account, so it cannot be changed."
    },
    invalidEmail: "Enter a valid email address.", invalidPhone: "Enter a Bangladesh mobile number, like 01712345678.", nameShort: "Please enter your name.", passShort: "Use at least 8 characters.", passDigit: "Include at least one number."
  },
  demo: {
    chip: "Demo · {{time}}", chipHint: "Shared demo session. It ends automatically.", ended: "Your demo session has ended", endedSub: "You can start a new one any time.", startNew: "Start a new demo",
    coachTitle: "Quick tour", coachSkip: "Skip tour",
    citizenCoach: ["Tap the red button to report a sample emergency.", "Pick what happened and where. Your request goes to the operator.", "Open your request to follow the helper live."],
    operatorCoach: ["New requests appear on the left, most urgent first.", "Open one to see the map, the details and suggested helpers.", "Offer the job to a helper. Watch the status update in real time."],
    responderCoach: ["A new job offer is waiting on your phone.", "Tap Accept to take it.", "Use the big button to say you set off, arrived, and finished."]
  },
  citizen: {
    greeting: "Hello, {{name}}", help: "I need help", helpSub: "Report an emergency in about a minute", active: "Your active request", noActive: "No active request. We hope it stays that way.",
    recent: "Past requests", viewAll: "See all", callFirst: "In danger to life? Call 999 now.", tabs: { all: "All", open: "Open", done: "Finished" }, searchPlaceholder: "Search by code or words",
    empty: "You have not asked for help yet.", emptySub: "When you do, it will show up here."
  },
  report: {
    title: "Ask for help", step: "Step {{n}} of {{total}}", s1: "What is happening?", s2: "Where are you?", s3: "Tell us more",
    danger: "Someone is in immediate danger", dangerSub: "Their life is at risk right now",
    useGps: "Use my location", gpsBusy: "Finding you…", gpsDone: "Location found", gpsFail: "We could not get your location. Please pick your area below.",
    division: "Division", district: "District", area: "Upazila, area or road", areaPh: "Example: Dhanmondi, Road 8A", landmark: "Landmark", landmarkPh: "Near a mosque, school, shop…",
    pickDivision: "Choose a division", pickDistrict: "Choose a district", describe: "What is happening?", describePh: "Write a line or two. Who needs help, and what do you see?", phone: "Phone number to reach you",
    phoneSub: "The helper may call you.", submit: "Send request", submitting: "Sending…", review: "Check and send", minChars: "Please write at least 10 characters.",
    needLocation: "Share your location or choose where you are.", sentTitle: "Help has been asked", sentSub: "Your request code is {{code}}. Stay where it is safe. We will update you here.", track: "Follow my request",
    tipsTitle: "While you wait", mapHint: "Move the pin to your exact spot.", mapTitle: "Your spot on the map"
  },
  track: {
    title: "Your request", code: "Code {{code}}", status: "Status", helper: "Your helper", helperWait: "Waiting for a helper", helperWaitSub: "An operator is finding the nearest person who is free.",
    arrivedAt: "Asked {{when}}", callHelper: "Call helper", cancel: "Cancel request", cancelTitle: "Cancel this request?", cancelSub: "Tell us why, so the team knows it is safe to stop.", cancelReason: "Reason (optional)",
    keep: "Keep request", cancelConfirm: "Yes, cancel", timeline: "What happened", where: "Where", details: "Details", share: "Share status", shareText: "My emergency request {{code}}: {{status}}.",
    rateTitle: "How did it go?", rateSub: "Your feedback helps the team improve.", rateComment: "Anything to add? (optional)", rateSend: "Send feedback", thanks: "Thank you for your feedback.",
    cancelled: "This request was cancelled.", done: "This request is finished.", callOperator: "Need to change something? Call the operator or 999.", away: "{{km}} km away", eta: "about {{n}} min"
  },
  responder: {
    greeting: "Hello, {{name}}", onDuty: "On duty", offDuty: "Off duty", goOn: "Go on duty", goOff: "Go off duty", offers: "New job offers", current: "Current job",
    none: "No job right now", noneSub: "Stay available. New jobs will appear here.", accept: "Accept job", decline: "Decline", declineTitle: "Decline this job?", declineReason: "Reason (optional)",
    advance: { Accepted: "I have set off", EnRoute: "I have arrived", OnScene: "Job finished" }, completed: "{{n}} jobs completed", reporter: "Caller", call: "Call caller", navigate: "Open in maps",
    history: "Past jobs", noHistory: "No past jobs yet.", location: "Share my live location", locationOn: "Sharing your location", locationOff: "Not sharing location", locationFail: "Location is blocked in your browser.",
    jobFrom: "Offered {{when}}", noProfile: "This account has no responder profile yet. Please contact an administrator.", note: "Add a note (optional)"
  },
  ops: {
    title: "Control room", queue: "Queue", views: { attention: "Needs action", progress: "In progress", open: "All open", finished: "Finished", all: "Everything" },
    kpi: { awaiting: "Waiting for review", dispatch: "Ready to dispatch", progress: "In progress", overdue: "Overdue", free: "Helpers free" },
    searchPlaceholder: "Search code, name, place…", allPriorities: "All urgency", allTypes: "All types", pickOne: "Choose a request", pickOneSub: "Select one from the list to see details and send help.",
    reporter: "Reporter", phone: "Phone", location: "Location", description: "What they said", review: "Review", confirmReview: "Confirm and mark checked", urgency: "Urgency", type: "Type", suggested: "Suggested: {{p}}", note: "Note (optional)",
    suggestHelpers: "Suggested helpers", matchType: "Right type of unit", closest: "Closest to the scene", distance: "{{km}} km away", noGps: "Location unknown", lastSeen: "Seen {{when}}", offer: "Send job", noHelpers: "No one is free right now.",
    waiting: "Waiting for the helper's answer", unassign: "Take them off", reject: "Close without action", rejectTitle: "Close without action?", rejectReason: "Reason (shown to the reporter)", rejectHelp: "For example: duplicate, false alarm.",
    closeIncident: "Close request", addNote: "Add a note", notePh: "Write a note for the team…", timeline: "Timeline", sla: "Respond within {{time}}", slaOver: "Overdue by {{time}}", sinceCreated: "Waiting {{time}}",
    helpersTitle: "Helpers", helpersEmpty: "No helpers yet.", job: "Job {{ref}}", fullMap: "Open the live map", mapTitle: "Live map", legend: "Legend", palette: "Search or jump to…", paletteHint: "Ctrl K",
    onScene: "On scene", all: "Everyone", live: "Live", paused: "Paused", newRequest: "New request: {{ref}}"
  },
  admin: {
    title: "Overview", days: { 7: "7 days", 30: "30 days", 90: "90 days" }, total: "Requests", open: "Still open", finished: "Finished", rating: "Average rating", ratings: "{{n}} ratings",
    ack: "Median time to check", disp: "Median time to dispatch", resolve: "Median time to resolve", perDay: "Requests per day", byType: "By type", byPriority: "By urgency", byStatus: "By status",
    topResponders: "Busiest responders", completed: "{{n}} done", noData: "No data for this period.",
    users: "People", usersSub: "Everyone who can sign in.", name: "Name", email: "Email", role: "Role", state: "Account", active: "Active", inactive: "Inactive", activate: "Switch on", deactivate: "Switch off",
    changeRole: "Change role", addStaff: "Add staff", staffTitle: "Add a staff account", unitLabel: "Unit", resetPassword: "Reset password", created: "Account created",
    tempPassword: "Temporary password", tempPasswordSub: "Share it privately. It is shown only once.", demoLocked: "Account changes are turned off in the shared demo.",
    audit: "Activity log", auditSub: "Who did what, newest first.", when: "When", who: "Who", what: "Action", roles: { Admin: "Administrator", Operator: "Operator", Responder: "Responder", Citizen: "Citizen" }, allRoles: "All roles", system: "System",
    actions: { StaffCreated: "Staff account created", RoleChanged: "Role changed", PasswordReset: "Password reset", UserActivated: "Account switched on", UserDeactivated: "Account switched off" }
  },
  profile: {
    title: "Your profile", saved: "Saved.", password: "Change password", current: "Current password", newPassword: "New password", changed: "Password changed.", demoNote: "Shared demo accounts cannot be edited.",
    address: "Home address", role: "Role"
  },
  notif: { title: "Notifications", none: "You are all caught up.", markAll: "Mark all as read", unread: "Unread only", open: "Open" },
  errors: {
    not_found: "We could not find that.", forbidden: "You do not have access to that.", invalid: "Please check the details and try again.", conflict: "Someone changed this just now. Please refresh.",
    stale: "Someone just updated this. We refreshed it for you.", already_offered: "A helper has already been offered this job.", already_assigned: "That helper or request already has an active job.",
    finish_assignment_first: "Finish your current job before changing availability.", feedback_done: "Feedback was already sent. Thank you.", not_waiting: "This request is no longer waiting for a helper.",
    offer_closed: "This offer is no longer open.", responder_busy_job: "This person has an active job. Move it first.", citizens_only: "Only citizen accounts can report an emergency.",
    operators_only: "Only operators can do that.", cannot_cancel: "A helper is already on this. Please call the operator to change it.", reason_required: "Please add a short reason.", busy_automatic: "Busy is set automatically when you accept a job.",
    rating_range: "Choose a rating from 1 to 5.", choose_type: "Choose what is happening.", name_email_required: "Name and email are required.", nothing_to_update: "Nothing to update.", cannot_reject: "Only requests that have not been sent out can be closed this way.",
    cannot_close: "Only finished requests can be closed.", set_available: "Go on duty before accepting.", location_required: "Share your location or choose where you are.", staff_roles: "Staff accounts can be Operator, Responder or Admin.",
    location_invalid: "That location is not valid.", no_responder_to_remove: "There is no helper to remove.", cannot_retriage: "This request can no longer be changed.", unknown_role: "Unknown role.", note_required: "Write a note first.",
    feedback_early: "You can leave feedback once the request is done.", own_role: "You cannot change your own role.", own_account: "You cannot switch off your own account.", responder_unavailable: "That helper is not available right now.",
    no_profile: "No responder profile.", demo_readonly: "This is not available in the demo.", unauthorized: "Please sign in again.", network: "Cannot reach the server. Check your connection.", server: "Something went wrong on our side. Please try again."
  },
  stats: { title: "Across Bangladesh, last 30 days", reports: "Requests received", helped: "Resolved", response: "Average time to send help", responders: "Responders on duty", recent: "Happening now" },
  notFound: { title: "Page not found", sub: "That page does not exist. Let us take you home.", home: "Go home" },
  tourReopen: "How this works",
  footer: { project: "Independent project. Not an official government service.", rights: "Open source under the MIT licence." }
};
export type Dict = typeof en;
