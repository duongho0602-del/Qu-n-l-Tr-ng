(function($){
  var role='teacher';
  $('.js-role').on('click',function(){role=$(this).data('role');$('#user').val(role=='teacher'?'gv.lan@nguyenedu.edu.vn':'PH.Hung@nguyenedu.edu.vn')});
  $('#login').on('submit',function(e){e.preventDefault();var v=$('#user').val().toLowerCase();
    location.href=v.indexOf('admin')===0?'admin.html':role=='teacher'?'teacher.html':'parent.html'});
  $('#eye').on('click',function(){var p=$('#pw');p.attr('type',p.attr('type')=='password'?'text':'password')});
})(jQuery);
