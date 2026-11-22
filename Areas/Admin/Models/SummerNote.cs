using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NewBiz.Areas.Admin.Models
{
    public class SummerNote
    {
        public SummerNote(string idEditor, bool loadLibrary = true)
        {
            IDEditor = idEditor;
            LoadLibrary = loadLibrary;
        }

        public string IDEditor { get; set; }
        public bool LoadLibrary { get; set; }
        public int Height { get; set; } = 400;

        public string toolBar { get; set; } = @"[
            ['style', ['style']],
            ['font', ['bold', 'underline', 'clear']],
            ['color', ['color']],
            ['para', ['ul', 'ol', 'paragraph']],
            ['table', ['table']],
            ['insert', ['link', 'elfinderFiles', 'video', 'elfinder']],
            ['view', ['fullscreen', 'codeview', 'help']]
        ]";
    }
}