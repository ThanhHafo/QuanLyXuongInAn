using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class Document
    {
        public int Id { get; set; }
        public string DuongDan { get; set; }
        public string Ten { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayChinhSua { get; set; }
        public string FolderName => Path.GetFileName(Path.GetDirectoryName(DuongDan));
    }
}
