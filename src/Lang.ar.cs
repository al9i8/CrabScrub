using System.Collections.Generic;

static class LangAr
{
    public static readonly Dictionary<string, string> Strings = new Dictionary<string, string>
    {
        // mascot remarks
        { "idle.1", "كيبوردك يناديك… يبي حمّام" },
        { "idle.2", "جاهز؟ اضغط ابدأ وخلنا ننظف" },
        { "idle.3", "شكلك ما نظفته من زمان، صح؟" },
        { "clean.1", "امسح براحتك، أنا ماسك كل شي" },
        { "clean.2", "هذا الفتات من أي سنة بالضبط؟" },
        { "clean.3", "التراكباد يلمع! تقريباً." },
        { "clean.4", "زر المسافة يشكرك من قلبه" },
        { "clean.5", "ريحة معقم… أحب هالريحة" },
        { "clean.6", "لو لقيت بطاطس تحت المفاتيح لا تاكلها" },
        { "clean.7", "شغل نظيف! حرفياً." },
        { "done", "تم! صار يلمع" },
        { "cancelled", "تم إلغاء التنظيف. كل شي انفتح" },
        { "unlocked", "فكيت القفل. كل شي رجع يشتغل" },

        // main window
        { "main.title", "إعدادات التنظيف" },
        { "row.duration", "المدة" },
        { "row.devices", "الأجهزة المقفلة" },
        { "btn.start", "ابدأ التنظيف" },
        { "btn.cancel", "إلغاء" },
        { "status.ready", "جاهز" },
        { "status.cleaning", "جاري التنظيف" },
        { "status.done", "انتهى" },
        { "hint.esc", "اضغط Esc مطولاً لمدة 3 ثواني لفك القفل." },
        { "hint.escHolding", "استمر ضاغط Esc… {0:0.0}" },
        { "cd.caption", "يفتح القفل تلقائياً عند انتهاء المؤقت" },
        { "dev.keyboard", "الكيبورد" },
        { "dev.mouse", "الماوس" },
        { "dev.touch", "شاشة اللمس" },
        { "dev.none", "لا شيء محدد" },
        { "dev.sep", " + " },

        // durations
        { "dur.30", "30 ثانية" },
        { "dur.60", "دقيقة واحدة" },
        { "dur.120", "دقيقتان" },
        { "dur.180", "3 دقائق" },
        { "dur.300", "5 دقائق" },
        { "dur.600", "10 دقائق" },
        { "dur.custom", "مخصصة…" },
        { "dur.seconds", "ثانية" },

        // settings
        { "set.title", "الإعدادات" },
        { "set.general", "عام" },
        { "set.language", "اللغة" },
        { "set.duration", "مدة التنظيف" },
        { "set.devices", "قفل الأجهزة" },
        { "set.about", "عن CrabScrub" },
        { "set.notify", "إشعار وصوت عند انتهاء التنظيف" },
        { "set.lockKeyboard", "قفل الكيبورد" },
        { "set.lockMouse", "قفل الماوس" },
        { "set.lockTouch", "قفل شاشة اللمس" },
        { "set.close", "إغلاق" },

        // about
        { "about.desc", "يقفل الكيبورد والماوس وشاشة اللمس لمدة محددة عشان تنظفها بدون ما تضغط شي بالغلط." },
        { "about.oss", "برنامج حر ومفتوح المصدر (رخصة MIT)." },
        { "about.repo", "مستودع GitHub" },
        { "about.dev", "تطوير: {0}" },

        // notifications and errors
        { "note.done", "انتهى التنظيف. تم فك قفل كل شي." },
        { "err.lock", "ما قدرت أقفل الإدخال، فلم يتم قفل أي شي." },
        { "err.nodevice", "اختر جهازاً واحداً على الأقل للقفل (الإعدادات > قفل الأجهزة)." },
        { "err.unlock", "ما قدرت أحرر خطافات الإدخال بشكل نظيف. الإدخال لم يعد محجوباً؛ أعد تشغيل CrabScrub إذا بقي شي غير طبيعي." },
        { "err.generic", "صار خطأ وتم فك قفل الإدخال.\n\n{0}" }
    };
}
