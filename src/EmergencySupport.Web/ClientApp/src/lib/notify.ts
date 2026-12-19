import i18n from "../i18n";

const rules: [RegExp, (m: RegExpMatchArray) => { en: string; bn: string }][] = [
  [/^We received your report (\S+)\./, (m) => ({ en: `We received your request ${m[1]}. An operator will check it shortly.`, bn: `আপনার অনুরোধ ${m[1]} পেয়েছি। অপারেটর খুব শিগগির যাচাই করবেন।` })],
  [/^New (\w+) (\w+) report (\S+) needs (?:triage|review)\./, (m) => ({ en: `New request ${m[3]} needs a check.`, bn: `নতুন অনুরোধ ${m[3]} যাচাই করতে হবে।` })],
  [/^New (\w+) (\w+) assignment (\S+) is waiting/, (m) => ({ en: `New job offer ${m[3]} is waiting for your answer.`, bn: `নতুন কাজ ${m[3]} আপনার উত্তরের অপেক্ষায় আছে।` })],
  [/^New offer: /, () => ({ en: "A new job offer is waiting for your answer.", bn: "নতুন একটি কাজ আপনার উত্তরের অপেক্ষায় আছে।" })],
  [/^Your request (\S+) was reviewed by an operator/, (m) => ({ en: `An operator checked your request ${m[1]} and is finding a responder.`, bn: `অপারেটর আপনার অনুরোধ ${m[1]} যাচাই করেছেন। এখন রেসপন্ডার খোঁজা হচ্ছে।` })],
  [/^(.+) \((\w+)\) accepted your request (\S+)/, (m) => ({ en: `${m[1]} accepted your request ${m[3]} and will head to you.`, bn: `${m[1]} আপনার অনুরোধ ${m[3]} গ্রহণ করেছেন, শিগগির রওনা দেবেন।` })],
  [/^(.+) accepted (\S+)\.$/, (m) => ({ en: `${m[1]} accepted ${m[2]}.`, bn: `${m[1]} ${m[2]} কাজটি নিয়েছেন।` })],
  [/^(.+) declined (\S+)\./, (m) => ({ en: `${m[1]} could not take ${m[2]}. It needs another responder.`, bn: `${m[1]} ${m[2]} নিতে পারেননি। অন্য একজন রেসপন্ডার লাগবে।` })],
  [/^(.+) has arrived for (\S+)\./, (m) => ({ en: `${m[1]} has arrived for ${m[2]}.`, bn: `${m[1]} ${m[2]}-এর জন্য পৌঁছে গেছেন।` })],
  [/^(.+) is on the way for (\S+)\./, (m) => ({ en: `${m[1]} is on the way for ${m[2]}.`, bn: `${m[1]} ${m[2]}-এর জন্য রওনা দিয়েছেন।` })],
  [/^(.+) resolved (\S+)\./, (m) => ({ en: `${m[1]} finished ${m[2]}.`, bn: `${m[1]} ${m[2]}-এর কাজ শেষ করেছেন।` })],
  [/^Your request (\S+) was resolved/, (m) => ({ en: `Your request ${m[1]} is done. Please tell us how it went.`, bn: `আপনার অনুরোধ ${m[1]}-এর কাজ শেষ হয়েছে। সেবাটি কেমন লাগল, জানাবেন?` })],
  [/^Your request (\S+) is now closed/, (m) => ({ en: `Your request ${m[1]} is closed. Thank you.`, bn: `আপনার অনুরোধ ${m[1]} বন্ধ করা হয়েছে। ধন্যবাদ।` })],
  [/^Your request (\S+) was closed: (.*?)(?: If this is wrong.*)?$/, (m) => ({ en: `Your request ${m[1]} was closed: ${m[2]} If this is wrong, report again or call 999.`, bn: `আপনার অনুরোধ ${m[1]} বন্ধ করা হয়েছে: ${m[2]} কিছু ভুল মনে হলে আবার অনুরোধ পাঠান বা ৯৯৯-এ ফোন করুন।` })],
  [/^Your request (\S+) is being re-assigned/, (m) => ({ en: `Your request ${m[1]} is being given to another responder.`, bn: `আপনার অনুরোধ ${m[1]} অন্য একজন রেসপন্ডারকে দেওয়া হচ্ছে।` })],
  [/^(\S+): you were taken off/, (m) => ({ en: `${m[1]}: an operator took you off this job.`, bn: `${m[1]}: অপারেটর আপনাকে এই কাজ থেকে সরিয়ে দিয়েছেন।` })],
  [/^(\S+) was cancelled by the reporter\. You are free/, (m) => ({ en: `${m[1]} was cancelled by the caller. You are free.`, bn: `${m[1]} অনুরোধকারী বাতিল করেছেন। আপনি এখন ফাঁকা আছেন।` })],
  [/^(\S+) was cancelled by the reporter/, (m) => ({ en: `${m[1]} was cancelled by the caller.`, bn: `${m[1]} অনুরোধকারী বাতিল করেছেন।` })],
  [/^(\S+) was closed by an operator/, (m) => ({ en: `${m[1]} was closed by an operator. No action needed.`, bn: `${m[1]} অপারেটর বন্ধ করেছেন। আপনাকে আর কিছু করতে হবে না।` })]
];

export function translateNotification(message: string): string {
  const lang = i18n.language === "en" ? "en" : "bn";
  for (const [re, fn] of rules) {
    const m = message.match(re);
    if (m) return fn(m)[lang];
  }
  return message;
}
